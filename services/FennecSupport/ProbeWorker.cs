using Npgsql;
namespace FennecSupport;
public record ProbeTarget(string Id,string Url);
public sealed class ProbeWorker(IConfiguration config,IHttpClientFactory factory,NpgsqlDataSource db,ILogger<ProbeWorker> log):BackgroundService{
 protected override async Task ExecuteAsync(CancellationToken ct){
  if(!config.GetValue<bool>("Monitoring:Enabled"))return;
  var targets=config.GetSection("Monitoring:Targets").Get<ProbeTarget[]>()??[];
  if(targets.Length>100||targets.Select(t=>t.Id).Distinct(StringComparer.Ordinal).Count()!=targets.Length||targets.Any(t=>string.IsNullOrWhiteSpace(t.Id)||t.Id.Length>100||!Uri.TryCreate(t.Url,UriKind.Absolute,out var uri)||uri.Scheme!="https"||!string.IsNullOrEmpty(uri.UserInfo)||!string.IsNullOrEmpty(uri.Query)))throw new InvalidOperationException("Invalid operator-managed probe configuration.");
  using var timer=new PeriodicTimer(TimeSpan.FromSeconds(30));using var client=factory.CreateClient("probes");
  do{foreach(var target in targets){
   bool ok=false;try{using var result=await client.GetAsync(target.Url,HttpCompletionOption.ResponseHeadersRead,ct);ok=result.IsSuccessStatusCode;}
   catch(OperationCanceledException) when(ct.IsCancellationRequested){return;}catch(HttpRequestException){}catch(TaskCanceledException){}
   try{await Record(target.Id,ok,ct);}catch(OperationCanceledException) when(ct.IsCancellationRequested){return;}catch(Exception e){log.LogWarning("Probe persistence failed: {ErrorType}",e.GetType().Name);}
  }}while(await timer.WaitForNextTickAsync(ct));
 }
 async Task Record(string id,bool ok,CancellationToken ct){
  await using var conn=await db.OpenConnectionAsync(ct);await using var tx=await conn.BeginTransactionAsync(ct);
  await using var init=new NpgsqlCommand("INSERT INTO fennec.probe_state(id) VALUES(@id) ON CONFLICT DO NOTHING",conn,tx);init.Parameters.AddWithValue("id",id);await init.ExecuteNonQueryAsync(ct);
  await using var select=new NpgsqlCommand("SELECT state,successes,failures,incident_id FROM fennec.probe_state WHERE id=@id FOR UPDATE",conn,tx);select.Parameters.AddWithValue("id",id);
  await using var reader=await select.ExecuteReaderAsync(ct);await reader.ReadAsync(ct);
  string old=reader.GetString(0);int s=ok?Math.Min(2,reader.GetInt32(1)+1):0,f=ok?0:Math.Min(3,reader.GetInt32(2)+1);Guid? incident=reader.IsDBNull(3)?null:reader.GetGuid(3);await reader.CloseAsync();
  var state=Domain.Probe(old,ok,s,f);
  if(state=="Down"&&old!="Down"){
   var opened=Guid.NewGuid();incident=opened;
   await using var cmd=new NpgsqlCommand("INSERT INTO fennec.incidents(id,target_id) VALUES(@incident,@id)",conn,tx);cmd.Parameters.AddWithValue("id",id);cmd.Parameters.AddWithValue("incident",opened);await cmd.ExecuteNonQueryAsync(ct);
   await Tickets.Event(conn,tx,"fennec.incident.opened.v1",opened,1,ct);
  }else if(state=="Up"&&old=="Down"&&incident is Guid closed){
   await using var cmd=new NpgsqlCommand("UPDATE fennec.incidents SET recovered_at=now() WHERE id=@incident AND recovered_at IS NULL",conn,tx);cmd.Parameters.AddWithValue("incident",closed);await cmd.ExecuteNonQueryAsync(ct);
   await Tickets.Event(conn,tx,"fennec.incident.recovered.v1",closed,2,ct);incident=null;
  }
  await using var update=new NpgsqlCommand("UPDATE fennec.probe_state SET state=@state,successes=@s,failures=@f,checked_at=now(),incident_id=@incident WHERE id=@id",conn,tx);
  update.Parameters.AddWithValue("state",state);update.Parameters.AddWithValue("s",s);update.Parameters.AddWithValue("f",f);update.Parameters.AddWithValue("id",id);update.Parameters.Add("incident",NpgsqlTypes.NpgsqlDbType.Uuid).Value=(object?)incident??DBNull.Value;await update.ExecuteNonQueryAsync(ct);await tx.CommitAsync(ct);
 }
 public static async Task<IResult> List(NpgsqlDataSource db,CancellationToken ct){
  await using var cmd=db.CreateCommand("SELECT id,state,checked_at FROM fennec.probe_state ORDER BY id LIMIT 100");
  await using var reader=await cmd.ExecuteReaderAsync(ct);var items=new List<object>();
  while(await reader.ReadAsync(ct))items.Add(new{id=reader.GetString(0),state=reader.GetString(1),checkedAt=reader.IsDBNull(2)?(DateTime?)null:reader.GetDateTime(2)});
  return Results.Ok(new{items});
 }
}

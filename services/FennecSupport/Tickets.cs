using System.Security.Claims;
using System.Text.Json;
using Npgsql;
namespace FennecSupport;
public static class Tickets{
 static string? Subject(ClaimsPrincipal user)=>user.FindFirst("sub")?.Value??user.FindFirst("user_id")?.Value;
 static void Add(NpgsqlCommand c,string key,object value)=>c.Parameters.AddWithValue(key,value);
 public static async Task<IResult> List(ClaimsPrincipal user,NpgsqlDataSource db,bool own,int? page,int? pageSize,CancellationToken ct){
  var actor=Subject(user);if(string.IsNullOrWhiteSpace(actor))return Results.Forbid();
  int p=Math.Clamp(page??1,1,10000),size=Math.Clamp(pageSize??25,1,100);
  await using var cmd=db.CreateCommand("SELECT id,number,subject,system,status,revision,created_at FROM fennec.tickets "+(own?"WHERE requester=@actor ":"")+"ORDER BY number DESC LIMIT @size OFFSET @offset");
  if(own)Add(cmd,"actor",actor);Add(cmd,"size",size);Add(cmd,"offset",(p-1)*size);
  await using var reader=await cmd.ExecuteReaderAsync(ct);var items=new List<object>();
  while(await reader.ReadAsync(ct))items.Add(new{id=reader.GetGuid(0),number=reader.GetInt64(1),subject=reader.GetString(2),system=reader.GetString(3),status=reader.GetString(4),revision=reader.GetInt32(5),createdAt=reader.GetDateTime(6)});
  return Results.Ok(new{items,page=p,pageSize=size});
 }
 public static async Task<IResult> Create(TicketRequest request,ClaimsPrincipal user,NpgsqlDataSource db,CancellationToken ct){
  var actor=Subject(user);if(string.IsNullOrWhiteSpace(actor))return Results.Forbid();
  if(!Domain.Valid(request))return Results.BadRequest(new{error="FENNEC_TICKET_INVALID"});
  var id=Guid.NewGuid();await using var conn=await db.OpenConnectionAsync(ct);await using var tx=await conn.BeginTransactionAsync(ct);
  await using var insert=new NpgsqlCommand("INSERT INTO fennec.tickets(id,requester,operation_id,subject,description,system) VALUES(@id,@actor,@op,@subject,@description,@system) ON CONFLICT(requester,operation_id) DO NOTHING",conn,tx);
  Add(insert,"id",id);Add(insert,"actor",actor);Add(insert,"op",request.OperationId);Add(insert,"subject",request.Subject!.Trim());Add(insert,"description",request.Description!.Trim());Add(insert,"system",request.System!);
  var created=await insert.ExecuteNonQueryAsync(ct)==1;
  if(created)await Event(conn,tx,"fennec.ticket.created.v1",id,1,ct);
  await using var query=new NpgsqlCommand("SELECT id,number,subject,description,system FROM fennec.tickets WHERE requester=@actor AND operation_id=@op",conn,tx);
  Add(query,"actor",actor);Add(query,"op",request.OperationId);
  await using var reader=await query.ExecuteReaderAsync(ct);
  if(!await reader.ReadAsync(ct))return Results.Conflict();
  if(reader.GetString(2)!=request.Subject.Trim()||reader.GetString(3)!=request.Description.Trim()||reader.GetString(4)!=request.System)return Results.Conflict(new{error="FENNEC_OPERATION_REUSED"});
  var ticketId=reader.GetGuid(0);var number=reader.GetInt64(1);await reader.CloseAsync();await tx.CommitAsync(ct);
  return Results.Ok(new{id=ticketId,number,created});
 }
 public static async Task<IResult> Change(Guid id,StatusRequest request,ClaimsPrincipal user,NpgsqlDataSource db,CancellationToken ct){
  var actor=Subject(user);if(string.IsNullOrWhiteSpace(actor))return Results.Forbid();
  await using var conn=await db.OpenConnectionAsync(ct);await using var tx=await conn.BeginTransactionAsync(ct);
  await using var query=new NpgsqlCommand("SELECT status,revision FROM fennec.tickets WHERE id=@id FOR UPDATE",conn,tx);Add(query,"id",id);
  await using var reader=await query.ExecuteReaderAsync(ct);if(!await reader.ReadAsync(ct))return Results.NotFound();
  var previous=reader.GetString(0);var revision=reader.GetInt32(1);await reader.CloseAsync();
  if(revision!=request.Revision)return Results.Conflict(new{error="FENNEC_REVISION_CONFLICT"});
  if(!Domain.Transition(previous,request.Status))return Results.BadRequest(new{error="FENNEC_STATUS_INVALID"});
  await using var update=new NpgsqlCommand("UPDATE fennec.tickets SET status=@status,revision=revision+1,updated_at=now() WHERE id=@id; INSERT INTO fennec.ticket_history(ticket_id,actor,previous_status,new_status,revision) VALUES(@id,@actor,@previous,@status,@revision)",conn,tx);
  Add(update,"id",id);Add(update,"status",request.Status!);Add(update,"actor",actor);Add(update,"previous",previous);Add(update,"revision",revision+1);await update.ExecuteNonQueryAsync(ct);
  await Event(conn,tx,"fennec.ticket.status-changed.v1",id,revision+1,ct);await tx.CommitAsync(ct);return Results.Ok(new{id,status=request.Status,revision=revision+1});
 }
 public static async Task Event(NpgsqlConnection conn,NpgsqlTransaction tx,string type,Guid aggregate,int revision,CancellationToken ct){
  await using var cmd=new NpgsqlCommand("INSERT INTO fennec.outbox(id,event_type,aggregate_id,payload) VALUES(@id,@type,@aggregate,CAST(@payload AS jsonb))",conn,tx);
  var id=Guid.NewGuid();Add(cmd,"id",id);Add(cmd,"type",type);Add(cmd,"aggregate",aggregate);Add(cmd,"payload",JsonSerializer.Serialize(new{eventId=id,eventType=type,aggregateId=aggregate,revision}));await cmd.ExecuteNonQueryAsync(ct);
 }
}

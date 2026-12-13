using System.Security.Claims;
using System.Text;
using System.Text.Json;
using FennecSupport;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

if(args.Contains("--self-test")){Domain.SelfTest();return;}
var b=WebApplication.CreateBuilder(args);
string Require(string key)=>b.Configuration[key] is {Length:>0} v?v:throw new InvalidOperationException("Missing configuration: "+key);
var secret=Require("Auth:Jwt:SecretKey");
if(Encoding.UTF8.GetByteCount(secret)<32)throw new InvalidOperationException("JWT key too short.");
b.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>{
 o.MapInboundClaims=false;
 o.TokenValidationParameters=new(){ValidateIssuer=true,ValidIssuer=Require("Auth:Jwt:Issuer"),ValidateAudience=true,ValidAudience=Require("Auth:Jwt:Audience"),ValidateIssuerSigningKey=true,IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),ValidateLifetime=true,RequireExpirationTime=true,RequireSignedTokens=true,ClockSkew=TimeSpan.FromSeconds(30),ValidAlgorithms=[SecurityAlgorithms.HmacSha256]};
});
string[] scopes=["fennec.support.tickets.view-own","fennec.support.tickets.view","fennec.support.tickets.create","fennec.support.tickets.edit-status","fennec.monitoring.targets.view"];
b.Services.AddAuthorization(o=>{foreach(var scope in scopes)o.AddPolicy(scope,p=>p.RequireAuthenticatedUser().RequireAssertion(c=>c.User.Claims.Where(x=>x.Type is "scope" or "scopes").SelectMany(x=>x.Value.Split([' ', ',', ';'],StringSplitOptions.RemoveEmptyEntries)).Contains(scope,StringComparer.Ordinal)));});
b.Services.AddSingleton(NpgsqlDataSource.Create(Require("Postgres:ConnectionString")));
b.Services.AddHealthChecks().AddCheck<DatabaseHealth>("postgres",tags:["ready"]);
b.Services.AddHttpClient("probes",c=>c.Timeout=TimeSpan.FromSeconds(8)).ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false});
b.Services.AddHostedService<ProbeWorker>();
var app=b.Build();
app.UseExceptionHandler(e=>e.Run(async c=>{c.Response.StatusCode=500;await c.Response.WriteAsJsonAsync(new{error="FENNEC_INTERNAL_ERROR",correlationId=c.TraceIdentifier});}));
app.UseAuthentication();app.UseAuthorization();
app.MapHealthChecks("/health/live",new HealthCheckOptions{Predicate=_=>false});
app.MapHealthChecks("/health/ready",new HealthCheckOptions{Predicate=x=>x.Tags.Contains("ready")});
var api=app.MapGroup("/api/fennec");
api.MapGet("/tickets/mine", (ClaimsPrincipal u,NpgsqlDataSource db,int? page,int? pageSize,CancellationToken ct)=>Tickets.List(u,db,true,page,pageSize,ct)).RequireAuthorization(scopes[0]);
api.MapGet("/tickets", (ClaimsPrincipal u,NpgsqlDataSource db,int? page,int? pageSize,CancellationToken ct)=>Tickets.List(u,db,false,page,pageSize,ct)).RequireAuthorization(scopes[1]);
api.MapPost("/tickets",Tickets.Create).RequireAuthorization(scopes[2]);
api.MapPatch("/tickets/{id:guid}/status",Tickets.Change).RequireAuthorization(scopes[3]);
api.MapGet("/monitoring/targets",ProbeWorker.List).RequireAuthorization(scopes[4]);
app.Run();

public sealed class DatabaseHealth(NpgsqlDataSource db):IHealthCheck{
 public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,CancellationToken ct=default){
  try{await using var cmd=db.CreateCommand("SELECT to_regclass('fennec.tickets') IS NOT NULL AND to_regclass('fennec.outbox') IS NOT NULL AND to_regclass('fennec.probe_state') IS NOT NULL AND to_regclass('fennec.incidents') IS NOT NULL");return (bool)(await cmd.ExecuteScalarAsync(ct)??false)?HealthCheckResult.Healthy():HealthCheckResult.Unhealthy();}
  catch{return HealthCheckResult.Unhealthy();}
 }
}

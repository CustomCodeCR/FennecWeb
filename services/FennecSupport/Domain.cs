namespace FennecSupport;
public record TicketRequest(string? Subject,string? Description,string? System,Guid OperationId);
public record StatusRequest(string? Status,int Revision);
public static class Domain {
 public static readonly string[] Systems = ["Dhole","Galago","Pangolin","Fennec","Infrastructure"];
 public static bool Valid(TicketRequest r) => r.OperationId!=Guid.Empty && r.Subject is not null && r.Subject.Trim().Length is >= 3 and <= 160 && r.Description is not null && r.Description.Trim().Length is >= 3 and <= 4000 && Systems.Contains(r.System,StringComparer.Ordinal);
 public static bool Transition(string from,string? to) => (from,to) switch {
 ("New","Assigned") or ("New","Cancelled") or ("Assigned","InProgress") or ("InProgress","Waiting") or ("Waiting","InProgress") or ("InProgress","Resolved") or ("Resolved","Closed") or ("Resolved","InProgress") or ("Closed","InProgress") => true, _=>false };
 public static string Probe(string state,bool success,int consecutiveSuccess,int consecutiveFailure) =>
   success && consecutiveSuccess>=2 ? "Up" : !success && consecutiveFailure>=3 ? "Down" : state;
 public static void SelfTest() {
  void Check(bool condition){if(!condition)throw new InvalidOperationException("Domain test failed.");}
  Check(Valid(new("Error","No funciona","Dhole",Guid.NewGuid())));
  Check(!Valid(new(" ","No funciona","Dhole",Guid.NewGuid())));
  Check(!Valid(new("Error","No funciona","Unknown",Guid.NewGuid())));
  Check(!Valid(new("Error","No funciona","Dhole",Guid.Empty)));
  Check(Transition("New","Assigned"));Check(!Transition("New","Closed"));Check(Transition("Closed","InProgress"));
  Check(Probe("Up",false,0,2)=="Up");Check(Probe("Up",false,0,3)=="Down");Check(Probe("Down",true,1,0)=="Down");Check(Probe("Down",true,2,0)=="Up");
  Console.WriteLine("Fennec domain checks passed.");
 }
}

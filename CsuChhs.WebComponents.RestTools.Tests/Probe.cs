using System.Reflection;
using Xunit.Abstractions;
public class Probe(ITestOutputHelper o){
 [Fact] public void P(){
  foreach(var asm in new[]{typeof(CsuChhs.WebComponents.Api.Exceptions.ObjectNotFoundException).Assembly, typeof(CsuChhs.Utils.Utilities.CustomProblemDetails).Assembly})
  foreach(var t in asm.GetExportedTypes().Where(t=>t.Name.Contains("Exception")||t.Name.Contains("ProblemDetails"))){
   o.WriteLine("== "+t.FullName+" : "+t.BaseType);
   foreach(var m in t.GetMembers(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly)) o.WriteLine("  "+m);
  }
  throw new Exception("x");
 }
}

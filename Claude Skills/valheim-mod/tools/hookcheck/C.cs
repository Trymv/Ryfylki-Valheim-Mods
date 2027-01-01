using System; using System.Collections.Generic; using System.IO; using System.Linq; using Mono.Cecil; using Mono.Cecil.Cil;
class C {
 static IEnumerable<TypeDefinition> All(IEnumerable<TypeDefinition> t)=>t.SelectMany(x=>new[]{x}.Concat(All(x.NestedTypes)));
 static IEnumerable<TypeDefinition> Bases(TypeDefinition t){while(t!=null){yield return t;t=t.BaseType?.Resolve();}}
 static string N(TypeReference t)=>(t is ByReferenceType b?b.ElementType:t).FullName;
 static bool Fits(TypeReference mine,TypeReference real){var a=N(mine);if(a==N(real)||a=="System.Object")return true;var d=(real is ByReferenceType b?b.ElementType:real).Resolve();return d!=null&&Bases(d).Any(x=>x.FullName==a);}
 static int bad,ok; static void Bad(string s){bad++;Console.WriteLine("BAD "+s);}
 static void Main(string[] a){
  var r=new DefaultAssemblyResolver(); foreach(var d in a.Skip(1)) r.AddSearchDirectory(d);
  var m=ModuleDefinition.ReadModule(a[0],new ReaderParameters{AssemblyResolver=r});
  foreach(var t in All(m.Types)){
   var at=t.CustomAttributes.Where(x=>x.AttributeType.Name=="HarmonyPatch").ToList(); if(at.Count==0) continue;
   var targets=new List<MethodDefinition>();
   var tm=t.Methods.FirstOrDefault(x=>x.Name=="TargetMethods");
   if(tm!=null){
     foreach(var body in new[]{tm}.Concat(t.NestedTypes.SelectMany(n=>n.Methods)).Where(x=>x.HasBody)){ TypeReference ty=null; foreach(var i in body.Body.Instructions){ if(i.OpCode==OpCodes.Ldtoken&&i.Operand is TypeReference tr) ty=tr; if(i.OpCode==OpCodes.Ldstr&&ty!=null){var f=Bases(ty.Resolve()).SelectMany(x=>x.Methods).FirstOrDefault(x=>x.Name==(string)i.Operand); if(f==null) Bad(t.Name+" "+i.Operand); else targets.Add(f); ty=null;} } }
   } else {
    TypeReference ty=null;string name=null;List<string> args=null; bool getter=false;
    foreach(var x in at) foreach(var c in x.ConstructorArguments){ if(c.Value is TypeReference q) ty=q; else if(c.Value is string s) name=s; else if(c.Value is CustomAttributeArgument[] arr) args=arr.Select(z=>((TypeReference)z.Value).FullName).ToList(); else if(c.Type.Name=="MethodType"&&(int)c.Value==1) getter=true; }
    var cand=ty==null?new List<MethodDefinition>():Bases(ty.Resolve()).Select(b=>b.Methods.Where(x=>x.Name==(getter?"get_":"")+name&&(args==null||x.Parameters.Select(p=>N(p.ParameterType)).SequenceEqual(args))).ToList()).FirstOrDefault(l=>l.Count>0)??new List<MethodDefinition>();
    if(cand.Count!=1){Bad(t.FullName+" -> "+ty?.Name+"."+name+" found "+cand.Count);continue;}
    targets.Add(cand[0]);
   }
   foreach(var g in targets) foreach(var pm in t.Methods.Where(x=>x.Name is "Prefix" or "Postfix" or "Finalizer")){ ok++; string w=t.Name+"."+pm.Name+" on "+g.DeclaringType.Name+"."+g.Name+": ";
     foreach(var p in pm.Parameters){ var n=p.Name;
      if(n=="__instance"){ if(g.IsStatic||!Fits(p.ParameterType,g.DeclaringType)) Bad(w+n); }
      else if(n=="__result"){ if(N(p.ParameterType)!=N(g.ReturnType)) Bad(w+n); }
      else if(n is "__state" or "__runOriginal" or "__originalMethod" or "__exception"){}
      else if(n.StartsWith("___")){ var f=Bases(g.DeclaringType).SelectMany(x=>x.Fields).FirstOrDefault(x=>x.Name==n.Substring(3)); if(f==null||!Fits(p.ParameterType,f.FieldType)) Bad(w+n); }
      else { var q=g.Parameters.FirstOrDefault(x=>x.Name==n); if(q==null||!Fits(p.ParameterType,q.ParameterType)) Bad(w+n); } } }
  }
  var ga=All(m.Types).FirstOrDefault(x=>x.Name=="GameAccess"); var cc=ga?.Methods.FirstOrDefault(x=>x.Name==".cctor");
  if(cc!=null){ TypeReference ty=null;string s=null; foreach(var i in cc.Body.Instructions){ if(i.Operand is TypeReference tr&&i.OpCode==OpCodes.Ldtoken) ty=tr; if(i.OpCode==OpCodes.Ldstr) s=(string)i.Operand;
    if(i.OpCode==OpCodes.Call&&i.Operand is GenericInstanceMethod gm&&gm.Name is "Method" or "Field" ){}
    if(i.OpCode==OpCodes.Call&&i.Operand is GenericInstanceMethod g2){ ok++;
      if(g2.Name=="Field"){var o=g2.GenericArguments[0];var f=Bases(o.Resolve()).SelectMany(x=>x.Fields).FirstOrDefault(x=>x.Name==s); if(f==null||N(f.FieldType)!=N(g2.GenericArguments[1])) Bad("Field "+o.Name+"."+s);}
      if(g2.Name=="Method"){var c=Bases(ty.Resolve()).SelectMany(x=>x.Methods).Where(x=>x.Name==s).ToList(); var ds=((GenericInstanceType)g2.GenericArguments[0]).GenericArguments.Select(N).ToList();
        if(c.Count!=1) Bad("Method "+s+" found "+c.Count); else {var w=(c[0].IsStatic?new string[0]:new[]{N(c[0].DeclaringType)}).Concat(c[0].Parameters.Select(p=>N(p.ParameterType))).Concat(N(c[0].ReturnType)=="System.Void"?new string[0]:new[]{N(c[0].ReturnType)}).ToList(); if(w.Count!=ds.Count||w.Skip(1).Where((z,k)=>z!=ds[k+1]).Any()) Bad("Method "+s+" "+string.Join(",",w)+" vs "+string.Join(",",ds));}} } } }
  Console.WriteLine(Path.GetFileName(a[0])+": "+ok+" checked, "+bad+" bad"); } }

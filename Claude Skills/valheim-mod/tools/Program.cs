using ICSharpCode.Decompiler;
using ICSharpCode.Decompiler.CSharp;
using ICSharpCode.Decompiler.TypeSystem;
var settings = new DecompilerSettings(LanguageVersion.Latest) { ThrowOnAssemblyResolveErrors = false };
var decompiler = new CSharpDecompiler(args[0], settings);
Directory.CreateDirectory(args[1]);
foreach (var typeName in args.Skip(2))
{
    File.WriteAllText(Path.Combine(args[1], typeName + ".cs"), decompiler.DecompileTypeAsString(new FullTypeName(typeName)));
    Console.WriteLine("ok " + typeName);
}

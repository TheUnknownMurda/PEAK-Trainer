using Mono.Cecil;

// Usage : Publicizer <Assembly-CSharp.dll d'origine> <dll de sortie>
if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: Publicizer <input.dll> <output.dll>");
    return 1;
}

var input = args[0];
var output = args[1];
var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(input)));

using var asm = AssemblyDefinition.ReadAssembly(input, new ReaderParameters
{
    AssemblyResolver = resolver,
    ReadingMode = ReadingMode.Immediate,
});

int types = 0, methods = 0, fields = 0;
foreach (var type in asm.MainModule.GetTypes())
{
    if (type.IsNested) { if (!type.IsNestedPublic) { type.IsNestedPublic = true; types++; } }
    else if (!type.IsPublic) { type.IsPublic = true; types++; }

    foreach (var m in type.Methods)
        if (!m.IsPublic) { m.IsPublic = true; methods++; }

    // Les champs qui portent le même nom qu'un événement (backing fields) restent privés,
    // sinon le compilateur C# voit deux membres ambigus.
    var eventNames = new HashSet<string>(type.Events.Select(e => e.Name));
    foreach (var f in type.Fields)
        if (!f.IsPublic && !eventNames.Contains(f.Name)) { f.IsPublic = true; fields++; }
}

Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
asm.Write(output);
Console.WriteLine($"Publicisé : {types} types, {methods} méthodes, {fields} champs -> {output}");
return 0;

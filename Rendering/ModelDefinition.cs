namespace ModelsViewer.Rendering;

public enum ModelKind { Generic, Chamber, Prince, Karoq, Mazda6 }

public sealed record ModelDefinition(string FilePath, string Name, ModelKind Kind)
{
    public static IEnumerable<ModelDefinition> Discover(string directory)
    {
        if (!Directory.Exists(directory)) return [];

        return Directory.EnumerateFiles(directory, "*.obj")
            .Select(path => Path.GetFileName(path).ToLowerInvariant() switch
            {
                "chamber.obj" => new ModelDefinition(path, "Подземелье - экран 1", ModelKind.Chamber),
                "prince.obj" => new ModelDefinition(path, "Принц Персии", ModelKind.Prince),
                "skoda_karoq_2018.obj" => new ModelDefinition(path, "Skoda Karoq 2018", ModelKind.Karoq),
                "mazda_6.obj" => new ModelDefinition(path, "Mazda 6", ModelKind.Mazda6),
                _ => new ModelDefinition(path, Path.GetFileNameWithoutExtension(path), ModelKind.Generic)
            })
            .OrderBy(model => model.Kind switch { ModelKind.Chamber => 0, ModelKind.Prince => 1, _ => 2 })
            .ThenBy(model => model.Name, StringComparer.CurrentCultureIgnoreCase);
    }
}

namespace ReplicaLibrary.Appearance;

public static class Appearance
{
    public static readonly IReadOnlyDictionary<string,string> Themes = new Dictionary<string,string>
    {
        ["base"] = "Реплика",
        ["bee"] = "Янтарь",
        ["childlike"] = "Пастель",
        ["forest"] = "Лес",
        ["moon"] = "Лунный свет",
        ["red"] = "Гранат",
        ["urban"] = "Город",
        ["y2k"] = "Неон"
    };
}

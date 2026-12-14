namespace NewsAggregator.Models;

/// <summary>Справочник категорий и ключевых слов для автоматической классификации.</summary>
public static class CategoryCatalog
{
    public static IReadOnlyList<Category> All { get; } = new List<Category>
    {
        new() { Id = "technology", Name = "Технологии", Keywords = new[] { "технолог", "искусственн", "нейросет", "смартфон", "интернет", "программ", "робот", "кибер", "tech", "ai" } },
        new() { Id = "sport", Name = "Спорт", Keywords = new[] { "спорт", "футбол", "хоккей", "теннис", "олимпи", "матч", "чемпион", "игрок", "тренер" } },
        new() { Id = "economy", Name = "Экономика", Keywords = new[] { "эконом", "бизнес", "рынок", "инфляц", "банк", "рубл", "акци", "инвест", "финанс" } },
        new() { Id = "science", Name = "Наука", Keywords = new[] { "наук", "исследован", "космос", "учен", "открыти", "эксперимент", "лаборатор" } },
        new() { Id = "politics", Name = "Политика", Keywords = new[] { "полит", "выбор", "парламент", "правительств", "президент", "санкц", "министр", "государств" } },
        new() { Id = "culture", Name = "Культура", Keywords = new[] { "культур", "кино", "фильм", "музык", "театр", "выставк", "книг", "артист", "фестивал" } },
        new() { Id = "society", Name = "Общество", Keywords = new[] { "общество", "образован", "школ", "университет", "регион", "город", "социаль", "происшеств" } },
        new() { Id = "world", Name = "Мир", Keywords = Array.Empty<string>() }
    };

    public static Category Find(string id) =>
        All.FirstOrDefault(category => category.Id == id) ?? All[^1];

    public static Category Classify(string title, string summary, string categoryHint = "")
    {
        var text = $"{title} {summary} {categoryHint}".ToLowerInvariant();

        foreach (var category in All.Where(category => category.Id != "world"))
        {
            if (category.Keywords.Any(keyword => text.Contains(keyword, StringComparison.OrdinalIgnoreCase)))
                return category;
        }

        return Find("world");
    }
}

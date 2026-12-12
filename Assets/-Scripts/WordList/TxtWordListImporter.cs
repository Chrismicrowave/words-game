using System.IO;

public static class TxtWordListImporter
{
    public static FileWordListProvider ImportFromTxt(
        string txtPath,
        System.Func<IWordListProvider, bool> allowOverwrite = null)
    {
        return ImportFromTxt(txtPath, out _, allowOverwrite);
    }

    public static FileWordListProvider ImportFromTxt(
        string txtPath,
        out string error,
        System.Func<IWordListProvider, bool> allowOverwrite = null)
    {
        error = null;
        var source = new LevelWordListProvider(txtPath, false);
        if (!source.IsValid)
        {
            error = source.LoadError;
            return null;
        }

        WordListLibraryContent content = WordListLibraryContent.FromProvider(source);
        if (!WordListLibraryService.TryValidateNewContent(content, out error))
            return null;

        string displayName = source.DisplayName;
        string jsonPath = Path.Combine(
            FileWordListProvider.GetWordListDirectory(),
            displayName + ".json"
        );

        var provider = new FileWordListProvider(jsonPath);
        if (allowOverwrite != null && !allowOverwrite(provider))
        {
            error = "The current word-list policy does not allow this import.";
            return null;
        }

        provider.SetName(displayName);
        provider.SetContent(content.LanguageMode, content.Words, content.ChineseWords, content.MixedWords);
        if (allowOverwrite != null && !allowOverwrite(provider))
        {
            error = "The imported content is not allowed by the current word-list policy.";
            return null;
        }

        provider.Save();

        return provider;
    }

    public static void ExportToTxt(IWordListProvider provider, string txtPath)
    {
        File.WriteAllLines(txtPath, provider.GetWords());
    }
}

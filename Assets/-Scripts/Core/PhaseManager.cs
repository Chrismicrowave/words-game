using System;
using System.Collections.Generic;
using UnityEngine;

public class PhaseManager : SingletonBehaviour<PhaseManager>
{
    [SerializeField] private GameConfig config;
    [SerializeField, Tooltip("Allow Chinese and mixed Chinese-English gameplay content. This does not affect the UI language.")]
    private bool allowChineseAndMixed = true;

    private IWordListProvider activeProvider;
    private LanguageMode activeLanguageMode = LanguageMode.English;
    private WordListLibraryService wordListLibrary;
    private bool subscribedToLibrary;
    private bool committingLocalMutation;
    private bool playerDataDeletionInProgress;
    private List<string> words = new List<string>();
    private List<ChineseWordEntry> chineseWords = new List<ChineseWordEntry>();
    private List<MixedWordEntry> mixedWords = new List<MixedWordEntry>();

    public int CurrentPhaseIndex { get; private set; }
    public string CurrentWord => (CurrentPhaseIndex < words.Count) ? words[CurrentPhaseIndex] : "";
    public int TotalPhases => words.Count;
    public bool HasMorePhases => CurrentPhaseIndex < words.Count - 1;
    public bool IsPlayerDataDeletionInProgress => playerDataDeletionInProgress;
    public IWordListProvider ActiveProvider => activeProvider;
    public IReadOnlyList<string> Words => words;
    public LanguageMode CurrentLanguageMode => activeProvider != null ? activeLanguageMode : LanguageMode.English;
    public bool AllowChineseAndMixed => config != null && config.RuntimeProfile != null
        ? config.RuntimeProfile.allowChineseAndMixed
        : allowChineseAndMixed;
    public GameConfigProfile ActiveProfile => config != null ? config.RuntimeProfile : null;
    public string PreferredProgressTrackPrefix => ChallengeTrackResolver.ResolvePreferredTrackPrefix(
#if UNITY_EDITOR || UNITY_WEBGL || FELLOWSHIP_REVIEW
        AllowChineseAndMixed, "en");
#else
        AllowChineseAndMixed, GetSelectedLocaleCode());
#endif
    public int CompletedChallengesForProfile =>
        ChallengeProgression.GetCompletedChallengesForTrack(PreferredProgressTrackPrefix);
    public bool IsCustomUnlockedForProfile => ActiveProfile != null
        && ActiveProfile.CanOpenCustomLists(CompletedChallengesForProfile);
    public bool CanAddWords => IsCustomUnlockedForProfile;
    public bool CanEditLists => IsCustomUnlockedForProfile;
    public bool HasReachedWordLimit => ActiveProfile != null
        && ActiveProfile.maxWordsPerList > 0
        && words.Count >= ActiveProfile.maxWordsPerList;
    private LevelMode currentLevelMode = LevelMode.Challenge;
    public LevelMode CurrentLevelMode
    {
        get => currentLevelMode;
        set
        {
            if (currentLevelMode == value) return;
            currentLevelMode = value;
            OnLevelModeChanged?.Invoke();
        }
    }

    /// <summary>Challenge mode and shipped Challenge sources keep their authored order.</summary>
    public bool IsChallengeOrderLocked => CurrentLevelMode == LevelMode.Challenge
        || (activeProvider is LevelWordListProvider levelProvider
            && LevelWordListProvider.IsChallengeFilePath(levelProvider.FilePath));
    public bool CanJumpToPhase => !IsChallengeOrderLocked;

    private static string GetSelectedLocaleCode()
    {
        try
        {
            var locale = UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale;
            return locale != null ? locale.Identifier.Code : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Total failed attempts during the current game session.</summary>
    public int TotalErrors { get; private set; }

    public void RecordFailure() => TotalErrors++;
    public void ResetErrors() => TotalErrors = 0;

    public event Action<string> OnPhaseWordChanged;
    public event Action OnWordListChanged;
    public event Action OnLevelModeChanged;
    public event Action<string> OnWordListLoadWarning;

    public string LastLoadError { get; private set; }
    public string LastLoadWarning { get; private set; }

    protected override void Awake()
    {
        base.Awake();
    }

    internal void SetWordListLibraryForTests(WordListLibraryService service)
    {
        if (subscribedToLibrary && wordListLibrary != null)
            wordListLibrary.ContentChanged -= HandleLibraryContentChanged;
        wordListLibrary = service;
        subscribedToLibrary = false;
    }

    private void EnsureWordListLibrary()
    {
        if (wordListLibrary == null)
            wordListLibrary = WordListLibraryService.Shared;
        if (subscribedToLibrary) return;
        wordListLibrary.ContentChanged += HandleLibraryContentChanged;
        subscribedToLibrary = true;
    }

    private void OnDestroy()
    {
        if (wordListLibrary != null)
        {
            if (subscribedToLibrary)
                wordListLibrary.ContentChanged -= HandleLibraryContentChanged;
            if (!playerDataDeletionInProgress && activeProvider is LevelWordListProvider levelProvider)
                wordListLibrary.ClearActiveProvider(levelProvider);
        }
    }

    public void SetPlayerDataDeletionInProgress(bool inProgress)
    {
        playerDataDeletionInProgress = inProgress;
    }

    /// <summary>Returns false without changing the active list when Chinese content is disabled.</summary>
    public bool LoadWordList(IWordListProvider provider)
    {
        if (playerDataDeletionInProgress)
        {
            LastLoadError = "Local player data deletion is in progress; the active list cannot be changed.";
            return false;
        }

        LastLoadError = null;
        LastLoadWarning = null;
        if (!CanLoadWordList(provider))
        {
            LastLoadError = "Chinese and mixed word lists are disabled; the current list was kept.";
            Debug.LogWarning("[PhaseManager] " + LastLoadError);
            return false;
        }

        if (!TryPrepareWordList(provider, out LanguageMode mode, out List<string> preparedWords,
            out List<ChineseWordEntry> preparedChinese, out List<MixedWordEntry> preparedMixed,
            out string warning, out string error))
        {
            LastLoadError = error;
            Debug.LogWarning("[PhaseManager] " + error);
            return false;
        }

        if (provider is LevelWordListProvider || activeProvider is LevelWordListProvider)
            EnsureWordListLibrary();

        if (wordListLibrary != null && activeProvider is LevelWordListProvider previousProvider
            && !ReferenceEquals(activeProvider, provider))
            wordListLibrary.ClearActiveProvider(previousProvider);

        activeProvider = provider;
        activeLanguageMode = mode;
        words = preparedWords;
        chineseWords = preparedChinese;
        mixedWords = preparedMixed;

        if (wordListLibrary != null && provider is LevelWordListProvider levelProvider)
            wordListLibrary.SetActiveProvider(levelProvider);

        ResetErrors(); // fresh session, clear failure count
        CurrentPhaseIndex = 0;
        LastLoadWarning = warning;
        OnWordListChanged?.Invoke();
        OnPhaseWordChanged?.Invoke(CurrentWord);
        if (!string.IsNullOrEmpty(LastLoadWarning))
        {
            Debug.LogWarning("[PhaseManager] " + LastLoadWarning);
            OnWordListLoadWarning?.Invoke(LastLoadWarning);
        }
        return true;
    }

    private static bool TryPrepareWordList(IWordListProvider provider, out LanguageMode mode,
        out List<string> playableWords, out List<ChineseWordEntry> playableChinese,
        out List<MixedWordEntry> playableMixed, out string warning, out string error)
    {
        mode = provider != null ? provider.LanguageMode : LanguageMode.English;
        playableWords = new List<string>();
        playableChinese = new List<ChineseWordEntry>();
        playableMixed = new List<MixedWordEntry>();
        warning = null;
        error = null;

        if (provider == null)
        {
            error = "The selected word list is unavailable; the current list was kept.";
            return false;
        }
        if (!Enum.IsDefined(typeof(LanguageMode), mode))
        {
            error = "The selected word list declares an unsupported language; the current list was kept.";
            return false;
        }
        if (provider is LevelWordListProvider levelProvider && !levelProvider.IsValid)
        {
            error = string.IsNullOrWhiteSpace(levelProvider.LoadError)
                ? "The selected word list is invalid; the current list was kept."
                : levelProvider.LoadError + " The current list was kept.";
            return false;
        }

        List<string> sourceWords = provider.GetWords() ?? new List<string>();
        List<ChineseWordEntry> sourceChinese = provider.GetChineseWords() ?? new List<ChineseWordEntry>();
        List<MixedWordEntry> sourceMixed = provider.GetMixedWords() ?? new List<MixedWordEntry>();
        bool hasChineseStructure = mode == LanguageMode.Chinese && sourceChinese.Count > 0;
        bool hasMixedStructure = mode == LanguageMode.Mixed && sourceMixed.Count > 0;
        bool maySkipLegacyRows = provider.IsEditable;
        var skipped = new List<string>();

        if (hasChineseStructure && sourceWords.Count > 0 && sourceWords.Count != sourceChinese.Count
            && !maySkipLegacyRows)
        {
            error = "The selected Chinese list has mismatched display and pronunciation entries; the current list was kept.";
            return false;
        }
        if (hasMixedStructure && sourceWords.Count > 0 && sourceWords.Count != sourceMixed.Count
            && !maySkipLegacyRows)
        {
            error = "The selected mixed list has mismatched display and pronunciation entries; the current list was kept.";
            return false;
        }

        int rowCount = hasChineseStructure ? sourceChinese.Count
            : hasMixedStructure ? sourceMixed.Count
            : sourceWords.Count;

        for (int i = 0; i < rowCount; i++)
        {
            ChineseWordEntry chinese = hasChineseStructure ? sourceChinese[i] : null;
            MixedWordEntry mixed = hasMixedStructure ? sourceMixed[i] : null;
            string display = hasChineseStructure
                ? chinese != null ? chinese.display : i < sourceWords.Count ? sourceWords[i] : string.Empty
                : hasMixedStructure ? BuildMixedDisplay(mixed, i < sourceWords.Count ? sourceWords[i] : string.Empty)
                : sourceWords[i];

            string inputTarget = WordListInputRules.BuildTypeTarget(display, mode, chinese, mixed);
            bool tooWide = DisplayWidthUtil.IsOverLimit(display, mode);
            bool hasPlayableStep = WordListInputRules.HasPlayableInput(inputTarget);
            if (tooWide || !hasPlayableStep)
            {
                string reason = tooWide ? "over the display-width limit" : "has no playable letter or digit key";
                if (tooWide && !hasPlayableStep)
                    reason = "over the display-width limit and has no playable key";
                if (!maySkipLegacyRows)
                {
                    error = "The selected word list entry " + (i + 1) + " " + reason
                        + "; the current list was kept.";
                    return false;
                }
                skipped.Add("entry " + (i + 1) + " " + reason);
                continue;
            }

            playableWords.Add(display);
            if (hasChineseStructure) playableChinese.Add(chinese);
            if (hasMixedStructure) playableMixed.Add(mixed);
        }

        if (hasChineseStructure && sourceWords.Count > 0 && sourceWords.Count != sourceChinese.Count)
            skipped.Add("unmatched Chinese display/pronunciation entries");
        if (hasMixedStructure && sourceWords.Count > 0 && sourceWords.Count != sourceMixed.Count)
            skipped.Add("unmatched mixed display/pronunciation entries");

        if (playableWords.Count == 0)
        {
            error = "No playable entries remain after the width and key checks; the current list was kept.";
            return false;
        }

        if (skipped.Count > 0)
        {
            int shown = Math.Min(skipped.Count, 6);
            string details = string.Join(", ", skipped.GetRange(0, shown));
            if (skipped.Count > shown)
                details += ", and " + (skipped.Count - shown) + " more";
            warning = "This saved local list has skipped " + details
                + ". The entries were skipped while loading and remain in the source file.";
        }

        error = null;
        return true;
    }

    private static string BuildMixedDisplay(MixedWordEntry mixed, string fallback)
    {
        if (mixed?.segments == null) return fallback ?? string.Empty;
        var display = new System.Text.StringBuilder();
        foreach (MixedSegmentData segment in mixed.segments)
        {
            if (segment == null) continue;
            if (segment.type == "english")
                display.Append(segment.text);
            else if (segment.entries != null)
                foreach (ChinesePhaseEntry entry in segment.entries)
                    if (entry != null) display.Append(entry.character);
        }
        return display.ToString();
    }

    /// <summary>Checks provider content rather than its declared mode so English-only mixed data remains usable.</summary>
    public bool CanLoadWordList(IWordListProvider provider)
    {
        if (provider == null) return false;
        return AllowChineseAndMixed || !ProviderContainsHan(provider);
    }

    /// <summary>Detects Han characters including supplementary and compatibility ideographs.</summary>
    public static bool ContainsHanCharacters(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;

        for (int i = 0; i < text.Length; i++)
        {
            int codePoint = text[i];
            if (char.IsSurrogate(text[i]))
            {
                if (!char.IsHighSurrogate(text[i]) || i + 1 >= text.Length || !char.IsLowSurrogate(text[i + 1]))
                    return true; // Conservatively reject malformed/split supplementary characters.

                codePoint = char.ConvertToUtf32(text, i);
                i++;
            }

            if (IsHanCodePoint(codePoint)) return true;
        }

        return false;
    }

    private static bool IsHanCodePoint(int codePoint)
    {
        return (codePoint >= 0x3400 && codePoint <= 0x4DBF)   // CJK Unified Ideographs Extension A
            || (codePoint >= 0x4E00 && codePoint <= 0x9FFF)   // CJK Unified Ideographs
            || (codePoint >= 0xF900 && codePoint <= 0xFAFF)   // CJK Compatibility Ideographs
            || (codePoint >= 0x20000 && codePoint <= 0x2A6DF) // Extension B
            || (codePoint >= 0x2A700 && codePoint <= 0x2B73F) // Extension C
            || (codePoint >= 0x2B740 && codePoint <= 0x2B81F) // Extension D
            || (codePoint >= 0x2B820 && codePoint <= 0x2CEAF) // Extension E
            || (codePoint >= 0x2CEB0 && codePoint <= 0x2EBEF) // Extension F
            || (codePoint >= 0x2EBF0 && codePoint <= 0x2EE5F) // Extension I
            || (codePoint >= 0x2F800 && codePoint <= 0x2FA1F) // Compatibility Ideographs Supplement
            || (codePoint >= 0x30000 && codePoint <= 0x3134F) // Extension G
            || (codePoint >= 0x31350 && codePoint <= 0x323AF); // Extension H
    }

    private static bool ProviderContainsHan(IWordListProvider provider)
    {
        if (provider == null) return false;

        var providerWords = provider.GetWords();
        if (ContainsHanCharacters(providerWords)) return true;

        var chineseEntries = provider.GetChineseWords();
        if (ChineseWordsContainHan(chineseEntries)) return true;

        var mixedEntries = provider.GetMixedWords();
        if (mixedEntries != null)
        {
            foreach (var word in mixedEntries)
                if (MixedEntryContainsHan(word)) return true;
        }

        return false;
    }

    private static bool ContainsHanCharacters(List<string> values)
    {
        if (values == null) return false;
        foreach (var value in values)
            if (ContainsHanCharacters(value)) return true;
        return false;
    }

    private static bool ChineseEntriesContainHan(List<ChinesePhaseEntry> entries)
    {
        if (entries == null) return false;
        foreach (var entry in entries)
            if (entry != null && ContainsHanCharacters(entry.character)) return true;
        return false;
    }

    private static bool ChineseWordsContainHan(List<ChineseWordEntry> entries)
    {
        if (entries == null) return false;
        foreach (var word in entries)
        {
            if (word != null &&
                (ContainsHanCharacters(word.display) || ChineseEntriesContainHan(word.entries)))
                return true;
        }
        return false;
    }

    private static bool MixedEntryContainsHan(MixedWordEntry word)
    {
        if (word?.segments == null) return false;
        foreach (var segment in word.segments)
        {
            if (segment == null) continue;
            if (ContainsHanCharacters(segment.text) || ChineseEntriesContainHan(segment.entries)) return true;
        }
        return false;
    }

    private bool CurrentListContainsHan()
    {
        return ProviderContainsHan(activeProvider)
            || ContainsHanCharacters(words)
            || ChineseWordsContainHan(chineseWords)
            || (mixedWords != null && mixedWords.Exists(MixedEntryContainsHan));
    }

    private bool CanModifyCurrentList(string addedText = null)
    {
        return activeProvider != null && activeProvider.IsEditable
            && (AllowChineseAndMixed
                || (!CurrentListContainsHan() && !ContainsHanCharacters(addedText)));
    }

    // Returns the ChineseWordEntry for the given index (null if not a Chinese list or out of range)
    public ChineseWordEntry GetChineseWord(int index)
    {
        if (CurrentLanguageMode != LanguageMode.Chinese) return null;
        if (index < 0 || index >= chineseWords.Count) return null;
        return chineseWords[index];
    }

    // Returns the MixedWordEntry for the given index (null if not a Mixed list or out of range)
    public MixedWordEntry GetMixedWord(int index)
    {
        if (CurrentLanguageMode != LanguageMode.Mixed) return null;
        if (index < 0 || index >= mixedWords.Count) return null;
        return mixedWords[index];
    }

    public bool AdvancePhase()
    {
        if (CurrentPhaseIndex >= words.Count - 1)
            return false;

        CurrentPhaseIndex++;
        OnPhaseWordChanged?.Invoke(CurrentWord);
        return true;
    }

    public void ResetToBeginning()
    {
        CurrentPhaseIndex = 0;
        OnPhaseWordChanged?.Invoke(CurrentWord);
    }

    public bool JumpToPhase(int index)
    {
        if (!CanJumpToPhase || index < 0 || index >= words.Count) return false;

        CurrentPhaseIndex = index;
        OnPhaseWordChanged?.Invoke(CurrentWord);
        return true;
    }

    public bool AddPhase(string word, int index = 0)
    {
        if (!CanAddWords || HasReachedWordLimit || !CanModifyCurrentList(word)) return false;

        WordListLibraryContent before = CaptureCurrentContent();
        index = Mathf.Clamp(index, 0, words.Count);
        LanguageMode languageBeforeMutation = CurrentLanguageMode;
        words.Insert(index, word);
        // Keep the current typed source rows intact until auto-normalization has matched
        // their display text and pinyin. The new row is English unless already Mixed.
        if (languageBeforeMutation == LanguageMode.Chinese)
            chineseWords.Insert(index, null);
        else if (languageBeforeMutation == LanguageMode.Mixed)
        {
            mixedWords.Insert(index, new MixedWordEntry
            {
                segments = new List<MixedSegmentData>
                {
                    new MixedSegmentData { type = "english", text = word }
                }
            });
        }
        return CommitCurrentMutation(before);
    }

    /// <summary>
    /// Adds a mixed/Chinese phase at the front of the list.
    /// If the current list is English-only, converts it to Mixed mode by wrapping
    /// existing entries as single-segment English MixedWordEntry objects.
    /// </summary>
    public bool AddMixedPhase(MixedWordEntry entry)
    {
        if (entry == null || entry.segments == null || !CanAddWords || HasReachedWordLimit || !CanModifyCurrentList()
            || (!AllowChineseAndMixed && MixedEntryContainsHan(entry)))
            return false;

        WordListLibraryContent before = CaptureCurrentContent();

        // Build display string for the phase list
        var sb = new System.Text.StringBuilder();
        foreach (var seg in entry.segments)
        {
            if (seg == null) return false;
            if (seg.type == "english") sb.Append(seg.text);
            else if (seg.entries != null)
                foreach (var e in seg.entries) sb.Append(e.character);
        }
        string display = sb.ToString();

        // Keep typed Chinese rows available as a separate exact-display source while
        // normalization combines them with this new typed Mixed row.
        if (CurrentLanguageMode == LanguageMode.Chinese)
        {
            mixedWords = new List<MixedWordEntry>();
            for (int i = 0; i < words.Count; i++) mixedWords.Add(null);
            chineseWords.Insert(0, null);
        }
        else if (CurrentLanguageMode == LanguageMode.English)
            ConvertCurrentWordsToMixed();

        mixedWords.Insert(0, LevelWordListProvider.CloneMixedWords(new List<MixedWordEntry> { entry })[0]);
        words.Insert(0, display);
        return CommitCurrentMutation(before);
    }

    public bool RemovePhase(int index)
    {
        if (!CanEditLists || !CanModifyCurrentList()) return false;
        if (index < 0 || index >= words.Count) return false;

        WordListLibraryContent before = CaptureCurrentContent();

        words.RemoveAt(index);
        // Keep mixedWords/chineseWords in sync so SaveCurrentList doesn't restore the deleted entry
        if (index < mixedWords.Count)  mixedWords.RemoveAt(index);
        if (index < chineseWords.Count) chineseWords.RemoveAt(index);

        if (!CommitCurrentMutation(before))
        {
            Debug.LogWarning("[PhaseManager] The word-list removal could not be saved; the original content was restored.");
            return false;
        }
        return true;
    }

    public bool MovePhase(int fromIndex, int toIndex)
    {
        if (IsChallengeOrderLocked || !CanEditLists || !CanModifyCurrentList()) return false;
        if (fromIndex < 0 || fromIndex >= words.Count) return false;
        if (toIndex < 0 || toIndex >= words.Count) return false;

        WordListLibraryContent before = CaptureCurrentContent();

        string word = words[fromIndex];
        words.RemoveAt(fromIndex);
        words.Insert(toIndex, word);

        // Keep mixedWords/chineseWords in sync so the move persists after save/reload
        if (fromIndex < mixedWords.Count && toIndex <= mixedWords.Count)
        {
            var mw = mixedWords[fromIndex];
            mixedWords.RemoveAt(fromIndex);
            mixedWords.Insert(toIndex, mw);
        }
        if (fromIndex < chineseWords.Count && toIndex <= chineseWords.Count)
        {
            var cw = chineseWords[fromIndex];
            chineseWords.RemoveAt(fromIndex);
            chineseWords.Insert(toIndex, cw);
        }

        if (!CommitCurrentMutation(before))
        {
            Debug.LogWarning("[PhaseManager] The word-list move could not be saved; the original content was restored.");
            return false;
        }
        return true;
    }

    public void SaveCurrentList()
    {
        if (!TrySaveCurrentList(out string error))
            Debug.LogWarning("[PhaseManager] The current word list could not be saved: " + error);
    }

    public bool TrySaveCurrentList(out string error)
    {
        return TryPersistCurrentContent(true, out error);
    }

    private bool CommitCurrentMutation(WordListLibraryContent previousContent)
    {
        WordListLibraryContent candidate = CaptureCurrentContent();
        LanguageMode fallback = previousContent != null ? previousContent.LanguageMode : candidate.LanguageMode;
        if (!WordListLibraryContentCodec.TryNormalizeAutoContent(candidate, fallback,
            out _, out _, out WordListLibraryContent normalized, out string error))
        {
            RestoreCurrentContent(previousContent);
            Debug.LogWarning("[PhaseManager] The word-list mutation could not be saved: " + error);
            return false;
        }

        if (!TryPersistCurrentContent(false, out error, normalized))
        {
            RestoreCurrentContent(previousContent);
            Debug.LogWarning("[PhaseManager] The current word list could not be saved: " + error);
            return false;
        }

        ApplyCurrentContentSnapshot(normalized);
        ResetAfterContentChange();
        return true;
    }

    private bool TryPersistCurrentContent(bool publishChange, out string error,
        WordListLibraryContent contentOverride = null)
    {
        if (playerDataDeletionInProgress)
        {
            error = "Local player data deletion is in progress; list edits cannot be saved.";
            return false;
        }

        error = null;
        if (!AllowChineseAndMixed && CurrentListContainsHan())
        {
            Debug.LogWarning("[PhaseManager] Chinese content is disabled; the current Chinese list was not saved.");
            error = "Chinese and mixed content is disabled by the active profile.";
            return false;
        }

        if (activeProvider is LevelWordListProvider lvlProvider)
        {
            EnsureWordListLibrary();
            WordListLibraryItem current = wordListLibrary.GetOrRegister(lvlProvider);
            if (current == null)
            {
                error = wordListLibrary.SidecarLoadError ?? "The Library metadata is unavailable.";
                return false;
            }
            WordListLibraryContent content = contentOverride ?? CaptureCurrentContent();
            bool changed = !string.Equals(current.ContentHash,
                WordListLibraryService.ComputeContentHash(content), StringComparison.Ordinal);
            committingLocalMutation = true;
            bool saved;
            WordListLibraryItem updated;
            try
            {
                saved = wordListLibrary.TrySaveListEdit(current.LocalListId,
                    current.Title, current.Description, current.Tags, current.IsFavorite,
                    content, out updated, out error);
            }
            finally { committingLocalMutation = false; }
            if (!saved) return false;

            activeProvider = updated.Provider;
            activeLanguageMode = updated.LanguageMode;
            wordListLibrary.SetActiveProvider(updated.Provider);
            if (changed && publishChange) ResetAfterContentChange();
            return true;
        }
        else if (activeProvider is FileWordListProvider fileProvider)
        {
            if (!fileProvider.IsEditable || !CanEditLists)
            {
                error = "The current word list is read-only or editing is locked by the active profile.";
                return false;
            }
            WordListLibraryContent before = CaptureCurrentContent();
            byte[] oldFile = null;
            if (!string.IsNullOrEmpty(fileProvider.FilePath) && System.IO.File.Exists(fileProvider.FilePath))
                oldFile = System.IO.File.ReadAllBytes(fileProvider.FilePath);
            try
            {
                WordListLibraryContent content = contentOverride ?? CaptureCurrentContent();
                fileProvider.SetContent(content.LanguageMode, content.Words, content.ChineseWords, content.MixedWords);
                fileProvider.Save();
            }
            catch (Exception ex)
            {
                RestoreCurrentContent(before);
                if (oldFile != null)
                {
                    try { System.IO.File.WriteAllBytes(fileProvider.FilePath, oldFile); }
                    catch (Exception restoreError)
                    {
                        error = ex.Message + " Original legacy file restore failed: " + restoreError.Message;
                        return false;
                    }
                }
                error = ex.Message;
                return false;
            }
            if (publishChange) ResetAfterContentChange();
            return true;
        }

        error = "The current word list does not support saving.";
        return false;
    }

    private WordListLibraryContent CaptureCurrentContent()
    {
        return new WordListLibraryContent
        {
            LanguageMode = CurrentLanguageMode,
            Words = new List<string>(words),
            ChineseWords = LevelWordListProvider.CloneChineseWords(chineseWords),
            MixedWords = LevelWordListProvider.CloneMixedWords(mixedWords)
        };
    }

    private void ApplyCurrentContentSnapshot(WordListLibraryContent content)
    {
        if (content == null) return;
        activeLanguageMode = content.LanguageMode;
        words = new List<string>(content.Words ?? new List<string>());
        chineseWords = LevelWordListProvider.CloneChineseWords(content.ChineseWords);
        mixedWords = LevelWordListProvider.CloneMixedWords(content.MixedWords);
    }

    private void ConvertCurrentWordsToMixed()
    {
        mixedWords = new List<MixedWordEntry>();
        if (activeLanguageMode == LanguageMode.Chinese && chineseWords.Count == words.Count)
        {
            foreach (ChineseWordEntry chinese in chineseWords)
            {
                mixedWords.Add(new MixedWordEntry
                {
                    segments = new List<MixedSegmentData>
                    {
                        new MixedSegmentData
                        {
                            type = "chinese",
                            entries = chinese != null ? LevelWordListProvider.CloneChineseWords(new List<ChineseWordEntry> { chinese })[0].entries : new List<ChinesePhaseEntry>()
                        }
                    }
                });
            }
        }
        else
        {
            foreach (string word in words)
            {
                mixedWords.Add(new MixedWordEntry
                {
                    segments = new List<MixedSegmentData>
                    {
                        new MixedSegmentData { type = "english", text = word }
                    }
                });
            }
        }
        chineseWords = new List<ChineseWordEntry>();
        activeLanguageMode = LanguageMode.Mixed;
    }

    private void RestoreCurrentContent(WordListLibraryContent content)
    {
        if (content == null) return;
        activeLanguageMode = content.LanguageMode;
        words = new List<string>(content.Words ?? new List<string>());
        chineseWords = LevelWordListProvider.CloneChineseWords(content.ChineseWords);
        mixedWords = LevelWordListProvider.CloneMixedWords(content.MixedWords);
        if (activeProvider is LevelWordListProvider levelProvider)
            levelProvider.SetContent(content.LanguageMode, content.Words, content.ChineseWords, content.MixedWords);
        else if (activeProvider is FileWordListProvider fileProvider)
            fileProvider.SetContent(content.LanguageMode, content.Words, content.ChineseWords, content.MixedWords);
    }

    private void ResetAfterContentChange()
    {
        CurrentPhaseIndex = 0;
        ResetErrors();
        OnWordListChanged?.Invoke();
        OnPhaseWordChanged?.Invoke(CurrentWord);
    }

    private void HandleLibraryContentChanged(WordListLibraryItem item)
    {
        if (committingLocalMutation || item == null || !(activeProvider is LevelWordListProvider levelProvider)) return;
        if (!string.Equals(item.LocalListId, levelProvider.GetListKey(), StringComparison.Ordinal)
            || !ReferenceEquals(item.Provider, levelProvider))
            return;

        // The service has already saved canonical content and sidecar before raising this event.
        LoadWordList(item.Provider);
    }
}

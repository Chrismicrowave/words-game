#if UNITY_EDITOR || UNITY_WEBGL || FELLOWSHIP_REVIEW
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Words.Community
{
    /// <summary>Session-only platform simulation used by the Fellowship players and Editor.</summary>
    internal sealed class BrowserCommunityGateway : ICommunityGateway
    {
        private const uint LocalAppId = 1;
        private const ulong LocalAccountId = 1;

        private sealed class Item
        {
            public CommunityItemKey Key;
            public string Title;
            public string Description;
            public string Hash;
            public byte[] Payload;
            public WordListLibraryContent Preview;
            public LanguageMode Language;
            public int WordCount;
            public bool IsOwned;
            public bool IsPublic;
            public bool IsLiked;
        }

        private readonly Dictionary<ulong, Item> items = new Dictionary<ulong, Item>();
        private ulong nextId = 100;
        public CommunityServiceState State { get; } =
            new CommunityServiceState(CommunityAvailability.Available, LocalAppId, LocalAccountId, 1);
        public event Action<CommunityServiceState> AvailabilityChanged { add { } remove { } }

        public static ICommunityService CreateService()
        {
            string root = Path.Combine(Application.temporaryCachePath, "FellowshipCommunity");
            return new GatewayCommunityService(new BrowserCommunityGateway(),
                new CommunityCacheStore(Path.Combine(root, "Cache")),
                Path.Combine(root, "Session"), LocalAppId,
                CommunityServiceRegistry.ResolvePublicationRequest);
        }

        [Serializable]
        private class Sample
        {
            public string name, description;
            public List<string> words;
            public List<ChineseWordEntry> chineseWords;
        }

        private BrowserCommunityGateway()
        {
            for (int i = 0; i < 2; i++)
            {
                var json = LevelWordListProvider.FellowshipRead(i + 2);
                if (string.IsNullOrEmpty(json)) break;
                var sample = JsonUtility.FromJson<Sample>(json);
                AddSample((ulong)i + 1, sample.name, sample.description, new WordListLibraryContent
                {
                    LanguageMode = i == 0 ? LanguageMode.English : LanguageMode.Chinese,
                    Words = sample.words,
                    ChineseWords = sample.chineseWords ?? new List<ChineseWordEntry>()
                });
            }
            if (items.Count > 0) return;
            AddSample(1, "Keep Holding", "A message your fingers may disagree with.",
                new WordListLibraryContent
                {
                    LanguageMode = LanguageMode.English,
                    Words = new List<string> { "keep", "holding", "still", "oops" }
                });
            AddSample(2, "Animals in Chinese", "A short list of animals. Type the pinyin shown in the puzzle.",
                new WordListLibraryContent
                {
                    LanguageMode = LanguageMode.Chinese,
                    Words = new List<string> { "熊猫", "企鹅", "海豚" },
                    ChineseWords = new List<ChineseWordEntry>
                    {
                        ChineseWord("熊猫", "xiong", "mao"),
                        ChineseWord("企鹅", "qi", "e"),
                        ChineseWord("海豚", "hai", "tun")
                    }
                });
        }

        private static ChineseWordEntry ChineseWord(string text, params string[] pinyin) =>
            new ChineseWordEntry
            {
                display = text,
                entries = text.Select((character, index) => new ChinesePhaseEntry
                {
                    character = character.ToString(),
                    pinyin = pinyin[index]
                }).ToList()
            };

        private void AddSample(ulong id, string title, string description, WordListLibraryContent content)
        {
            if (!CommunityContentCodec.TryEncode(content, CommunityContentCodec.CurrentSchemaVersion,
                out byte[] payload, out CommunityDecodedContent decoded, out CommunityError error))
            {
                Debug.LogError("Could not load a Fellowship sample list. " + error.Message);
                return;
            }
            var item = new Item { Key = new CommunityItemKey(LocalAppId, id), IsPublic = true };
            Fill(item, title, description, payload, decoded);
            items.Add(id, item);
        }

        private static void Fill(Item item, string title, string description, byte[] payload,
            CommunityDecodedContent decoded)
        {
            item.Title = title;
            item.Description = description;
            item.Payload = payload;
            item.Hash = decoded.ContentHash;
            item.Preview = decoded.Content;
            item.Language = decoded.Content.LanguageMode;
            switch (item.Language)
            {
                case LanguageMode.Chinese:
                    item.WordCount = decoded.Content.ChineseWords.Count;
                    break;
                case LanguageMode.Mixed:
                    item.WordCount = decoded.Content.MixedWords.Count;
                    break;
                default:
                    item.WordCount = decoded.Content.Words.Count;
                    break;
            }
        }

        private static string Author(Item item) => item.IsOwned ? "You" : "Sample list";
        private static CommunityRemoteStatus Status(Item item) => item.IsPublic
            ? CommunityRemoteStatus.Available : CommunityRemoteStatus.Private;

        private static CommunityDetails Details(Item item) => new CommunityDetails(item.Key,
            item.Title, Author(item), item.Description, item.Language, item.WordCount,
            item.IsLiked ? 1 : 0, item.IsLiked, false, Status(item), null,
            item.IsOwned ? LocalAccountId : 0, item.Hash) { PreviewContent = item.Preview };

        public Task<CommunityResult<CommunityPage>> QueryAsync(CommunityQuery query, CancellationToken token)
        {
            if (token.IsCancellationRequested) return Canceled<CommunityPage>();
            var results = items.Values.Where(item => item.IsPublic && item.Payload != null
                && (!query.Language.HasValue || query.Language.Value == item.Language)
                && (Contains(item.Title, query.SearchText) || Contains(item.Description, query.SearchText)));
            var ordered = query.Sort == CommunitySort.Popular
                ? results.OrderByDescending(item => item.IsLiked).ThenBy(item => item.Key.RemoteItemId)
                : results.OrderByDescending(item => item.IsOwned).ThenBy(item => item.Key.RemoteItemId);
            return Success(new CommunityPage(ordered.Select(Details), string.Empty, false));
        }

        public Task<CommunityResult<CommunityDetails>> GetDetailsAsync(CommunityItemKey key, CancellationToken token)
        {
            if (token.IsCancellationRequested) return Canceled<CommunityDetails>();
            return TryGet(key, out Item item)
                ? Success(Details(item)) : Missing<CommunityDetails>();
        }

        public Task<CommunityResult<CommunityDownloadReceipt>> DownloadAsync(CommunityItemKey key,
            IProgress<CommunityTransferProgress> progress, CancellationToken token)
        {
            if (token.IsCancellationRequested) return Canceled<CommunityDownloadReceipt>();
            if (!TryGet(key, out Item item) || !item.IsPublic || item.Payload == null)
                return Missing<CommunityDownloadReceipt>();
            return Success(new CommunityDownloadReceipt(key, CommunityContentCodec.CurrentSchemaVersion,
                item.Hash, item.Title, Author(item), item.Payload));
        }

        public Task<CommunityResult<CommunityVoteState>> VoteUpAsync(CommunityItemKey key, CancellationToken token)
        {
            if (token.IsCancellationRequested) return Canceled<CommunityVoteState>();
            if (!TryGet(key, out Item item) || !item.IsPublic) return Missing<CommunityVoteState>();
            item.IsLiked = true;
            return Success(new CommunityVoteState(true, 1));
        }

        public Task<CommunityResult<CommunityPage>> QueryOwnedAsync(uint consumerAppId,
            string continuationToken, CancellationToken token)
        {
            if (token.IsCancellationRequested) return Canceled<CommunityPage>();
            var owned = items.Values.Where(item => item.IsOwned && item.Key.ConsumerAppId == consumerAppId);
            return Success(new CommunityPage(owned.Select(Details), string.Empty, false));
        }

        public Task<CommunityResult<CommunityCreateReceipt>> CreatePublicationAsync(uint consumerAppId,
            CancellationToken token)
        {
            if (token.IsCancellationRequested) return Canceled<CommunityCreateReceipt>();
            var key = new CommunityItemKey(consumerAppId, nextId++);
            items.Add(key.RemoteItemId, new Item { Key = key, IsOwned = true });
            return Success(new CommunityCreateReceipt(key, false));
        }

        public Task<CommunityResult<CommunityRemoteItemState>> SubmitPublicationAsync(CommunitySubmitRequest request,
            IProgress<CommunityTransferProgress> progress, CancellationToken token)
        {
            if (token.IsCancellationRequested) return Canceled<CommunityRemoteItemState>();
            if (!TryGetOwned(request.Key, out Item item)) return Missing<CommunityRemoteItemState>();
            byte[] payload = request.CopyPayload();
            if (!CommunityContentCodec.TryDecodeAndValidate(payload, request.SchemaVersion, request.ContentHash,
                out CommunityDecodedContent decoded, out CommunityError error))
                return Task.FromResult(CommunityResult<CommunityRemoteItemState>.Failure(error));

            Fill(item, request.Title, request.Description, payload, decoded);
            item.IsPublic = true;
            return Success(ItemState(item));
        }

        public Task<CommunityResult<CommunityDeleteReceipt>> DeleteItemAsync(CommunityItemKey key,
            CancellationToken token)
        {
            if (token.IsCancellationRequested) return Canceled<CommunityDeleteReceipt>();
            if (!TryGetOwned(key, out _)) return Missing<CommunityDeleteReceipt>();
            items.Remove(key.RemoteItemId);
            return Success(new CommunityDeleteReceipt(key));
        }

        public Task<CommunityResult<CommunityRemoteItemState>> SetVisibilityAsync(CommunityItemKey key,
            CommunityVisibility visibility, CancellationToken token)
        {
            if (token.IsCancellationRequested) return Canceled<CommunityRemoteItemState>();
            if (!TryGetOwned(key, out Item item)) return Missing<CommunityRemoteItemState>();
            item.IsPublic = visibility == CommunityVisibility.Public;
            return Success(ItemState(item));
        }

        private bool TryGet(CommunityItemKey key, out Item item)
        {
            item = null;
            return key.ConsumerAppId == LocalAppId && items.TryGetValue(key.RemoteItemId, out item);
        }

        private bool TryGetOwned(CommunityItemKey key, out Item item) => TryGet(key, out item) && item.IsOwned;

        private static CommunityRemoteItemState ItemState(Item item) => new CommunityRemoteItemState(
            item.Key, Status(item), item.IsPublic ? CommunityVisibility.Public : CommunityVisibility.Private);

        private static bool Contains(string text, string term) =>
            string.IsNullOrEmpty(term) || (!string.IsNullOrEmpty(text)
                && text.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);

        private static Task<CommunityResult<T>> Success<T>(T value) =>
            Task.FromResult(CommunityResult<T>.Success(value));

        private static Task<CommunityResult<T>> Canceled<T>() =>
            Task.FromResult(CommunityResult<T>.Canceled());

        private static Task<CommunityResult<T>> Missing<T>() => Task.FromResult(CommunityResult<T>.Failure(
            new CommunityError(CommunityErrorCode.NotFound, "This list is unavailable in the offline mockup.")));
    }
}
#endif

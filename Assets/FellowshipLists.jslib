mergeInto(LibraryManager.library, {
    FellowshipRead: function (slot) {
        var lists = window["stickyReviewLists"];
        if (!lists || !lists[slot]) return 0;
        var s = lists[slot];
        var n = lengthBytesUTF8(s) + 1;
        var buffer = _malloc(n);
        stringToUTF8(s, buffer, n);
        return buffer;
    }
});

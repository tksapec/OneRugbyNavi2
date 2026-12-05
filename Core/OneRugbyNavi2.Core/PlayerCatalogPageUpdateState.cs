namespace OneRugbyNavi2;

/// <summary>Tracks page visibility separately from shared catalog update and initial-load work.</summary>
internal sealed class PlayerCatalogPageUpdateState
{
    private bool _visible;
    private bool _initialLoadInProgress;
    private bool _catalogUpdateInProgress;
    private bool _pendingCatalogUiRefresh;

    public bool IsVisible => _visible;
    public bool IsCatalogUpdateInProgress => _catalogUpdateInProgress;

    public void SetVisible(bool visible) => _visible = visible;

    public bool TryBeginInitialLoad()
    {
        if (_initialLoadInProgress) return false;
        _initialLoadInProgress = true;
        return true;
    }

    public void CompleteInitialLoad() => _initialLoadInProgress = false;

    public bool TryBeginCatalogUpdate()
    {
        if (_initialLoadInProgress || _catalogUpdateInProgress) return false;
        _catalogUpdateInProgress = true;
        return true;
    }

    /// <returns>True when the page is visible and may apply its UI refresh now.</returns>
    public bool CompleteCatalogUpdate()
    {
        _catalogUpdateInProgress = false;
        if (_visible) return true;
        _pendingCatalogUiRefresh = true;
        return false;
    }

    public bool TryConsumePendingCatalogUiRefresh()
    {
        if (!_visible || !_pendingCatalogUiRefresh) return false;
        _pendingCatalogUiRefresh = false;
        return true;
    }
}

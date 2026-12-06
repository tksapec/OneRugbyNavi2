using Xunit;
using OneRugbyNavi2;

namespace OneRugbyNavi2.Core.Tests;

public sealed class PlayerCatalogPageUpdateStateTests
{
    [Fact]
    public void Update_remains_exclusive_across_disappear_and_reappear()
    {
        var state = new PlayerCatalogPageUpdateState();
        state.SetVisible(true);

        Assert.True(state.TryBeginCatalogUpdate());
        state.SetVisible(false);
        state.SetVisible(true);

        Assert.False(state.TryBeginCatalogUpdate());
        Assert.True(state.IsCatalogUpdateInProgress);
        Assert.True(state.CompleteCatalogUpdate());
        Assert.True(state.TryBeginCatalogUpdate());
    }

    [Fact]
    public void Hidden_completion_defers_view_refresh_until_reappearance()
    {
        var state = new PlayerCatalogPageUpdateState();
        state.SetVisible(true);
        Assert.True(state.TryBeginCatalogUpdate());

        state.SetVisible(false);
        Assert.False(state.CompleteCatalogUpdate());
        Assert.False(state.TryConsumePendingCatalogUiRefresh());
        state.SetVisible(true);

        Assert.True(state.TryConsumePendingCatalogUiRefresh());
        Assert.False(state.TryConsumePendingCatalogUiRefresh());
    }

    [Fact]
    public void Initial_load_excludes_catalog_update_until_load_completes()
    {
        var state = new PlayerCatalogPageUpdateState();
        Assert.True(state.TryBeginInitialLoad());
        Assert.False(state.TryBeginCatalogUpdate());
        state.CompleteInitialLoad();
        Assert.True(state.TryBeginCatalogUpdate());
    }
}

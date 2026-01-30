
namespace RPG.UI;

internal interface IUILayerManagement
{
    void SetLayerActive(UILayer layer, bool enabled, UILayerActivationFlags flags = UILayerActivationFlags.None);
    void BringToFront(UILayer layer);
}

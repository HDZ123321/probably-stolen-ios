// Aliases that keep the decompiled mod sources readable once they live in the same
// assembly as the game.
//
// ilspycmd prints UnityEngine object references as `(Object)(object)x` and null
// tests as `(Object)null` (1550 + 1331 sites across 112 files); inside a mod
// namespace that collides with System.Object (CS0104). The game's own decompiled
// sources never spell `Object` bare (`grep -c "(Object)(object)" Assembly-CSharp`
// is 0), so the alias shadows nothing.
global using Object = UnityEngine.Object;

// Nested types lose their enclosing type when ilspycmd writes them out. The
// original mods resolved them through `using static` or the enclosing scope; the
// aliases below restore that resolution for every mod file at once.
global using FontRole = FontLoader.FontRole;
global using Style = CustomUIManager.Style;
global using Section = GameOptionRegistry.Section;
global using IPendingValues = GameOptionRegistry.IPendingValues;
global using ClientIntent = StoreClient.ClientIntent;
global using SpriteEntry = SpriteDict.SpriteEntry;
global using TagSpec = TabletUI.TagSpec;
global using Transition = UnityEngine.UI.Selectable.Transition;
global using Mode = UnityEngine.UI.Navigation.Mode;
global using InputButton = UnityEngine.EventSystems.PointerEventData.InputButton;
global using ButtonClickedEvent = UnityEngine.UI.Button.ButtonClickedEvent;

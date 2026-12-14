# Screens, tabs and transitions

Reference for `unity-ui-ugui`. A screen is a Prefab you activate; a tab is a sub-container you show.

---

## 1. Screen as a Prefab

```
Assets/_Project/Prefabs/UI/
├── UI_MainMenu.prefab
├── UI_Pause.prefab
└── UI_Settings.prefab
```

Rules:

- Each screen is one Prefab with its own `Canvas` or a root panel inside a shared Canvas.
- Opening = `SetActive(true)` or `Instantiate`, never building widgets in code.
- Closing = `SetActive(false)`; do not `Destroy` a screen that will reopen.
- The screen root owns a `CanvasGroup` so it can fade and block input without being disabled.

```csharp
public class ScreenView : MonoBehaviour
{
    [SerializeField] private CanvasGroup _group;

    public void Show() { gameObject.SetActive(true); _group.alpha = 1f; _group.interactable = true; }
    public void Hide() { _group.alpha = 0f; _group.interactable = false; gameObject.SetActive(false); }
}
```

---

## 2. Who decides which screen is open

The UI does not own the game state. One owner (a menu controller or the game flow) decides, and the screens expose `Show` / `Hide`.

| Owner | Knows |
|---|---|
| Menu flow | Which screen is active, back navigation |
| Game state | Paused, playing, dead |
| Screen view | Its own widgets |

A button does not call `FindObjectOfType<GameManager>()`. It raises an event; the flow decides.

---

## 3. Tabs

```
Panel_Settings
├── TabBar                  ToggleGroup
│   ├── Tab_Audio           Toggle
│   ├── Tab_Video           Toggle
│   └── Tab_Controls        Toggle
└── Content
    ├── Panel_Audio
    ├── Panel_Video
    └── Panel_Controls
```

| Rule | Why |
|---|---|
| One `ToggleGroup` for the bar | Only one active at a time, for free |
| One panel per tab, same order | Predictable pairing |
| Show/hide panels, never rebuild | Keeps scroll and field values |
| Tab content in a Prefab if large | Keeps the screen readable |

Wire it in the Inspector with each `Toggle.onValueChanged` → show the matching panel, or with one small controller that maps index to panel. Both are fine; a script per tab is not.

---

## 4. Popups and stacking

| Need | Pattern |
|---|---|
| Confirmation dialog | Prefab instantiated under a `Canvas_Popup` with higher sorting order |
| Several open at once | A stack: push on open, pop on close |
| Modal | Full-screen `Image` with `Raycast Target` on, behind the dialog |
| Toast | One instance, reused, auto-hidden by a timer |

The modal backdrop is a full-screen transparent `Image` with raycast enabled. It is what stops clicks reaching the screen behind — not a script that disables every button.

---

## 5. Transitions

| Transition | Do | Do not |
|---|---|---|
| Fade | `CanvasGroup.alpha` | Animate every child alpha |
| Slide | `anchoredPosition` of a panel | Move the Canvas |
| Scale pop | `localScale` on the dialog | Scale the screen root |
| Cross-fade between screens | Two `CanvasGroup`s, one tween | Reload the scene |

Keep durations short: 0.1–0.25 s. Longer feels slow after the third time.

Tweens must survive a disabled object or be stopped on disable; a tween that keeps writing to a hidden object is a leak.

---

## 6. Input and the Event System

| Piece | Rule |
|---|---|
| `EventSystem` | Exactly one **active** across the loaded scenes; with a Bootstrap it lives there |
| Input module | `StandaloneInputModule` (legacy) or `InputSystemUIInputModule` (new Input System) |
| `GraphicRaycaster` | Required on every Canvas that takes input |
| Keyboard/controller navigation | `Navigation` settings on `Selectable`; set a default selected element |
| Focus after closing a popup | Return to the button that opened it |

Without a default selected element, controller and keyboard navigation start nowhere.

---

## 7. Checklist

- [ ] Each screen is a Prefab, activated and deactivated.
- [ ] Screens expose `Show`/`Hide`, not game logic.
- [ ] One owner decides which screen is open.
- [ ] Tabs use one `ToggleGroup` and one panel each.
- [ ] Popups stack; the modal backdrop blocks clicks.
- [ ] Transitions use `CanvasGroup` and finish or stop on disable.
- [ ] One `EventSystem` active across the loaded scenes, correct input module, default selection set.

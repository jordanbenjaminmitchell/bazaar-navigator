# Bazaar Navigator

[Open the guide](https://jordanbenjaminmitchell.github.io/bazaar-navigator/) · [Download index.html](https://github.com/jordanbenjaminmitchell/bazaar-navigator/raw/refs/heads/main/index.html)

A mobile reference for all eight heroes in The Bazaar. The single HTML file contains its own art, stats and scripts. Save the file and open it in a browser for offline use.

## Using the guide for review

1. Pick your hero and day. Tap **+ Own** for items on your board or in your stash.
2. Check **Builds** for overlap. Pin a path to keep the guide focused on it, or unpin to let your inventory drive suggestions.
3. Drag across a board to inspect item effects. Tap a card for tiers, shops, enchants and alternate builds.
4. In **My run**, crop one item from a screenshot to compare it with the hero's art. Verify matches yourself. The image stays in your browser.

Your run is saved locally per hero when browser storage is available. A downloaded copy and the hosted page use separate storage.

## Coverage

Season 21, patch 21.0, December 30, 2026. Includes 247 selected items, 64 paths, six recorded Dragons wins and a Superfan calculator. Suggested boards are illustrative. Overlap counts core items three times and other items once. It does not predict the outcome of a fight.

<a id="desktop"></a>
## Windows board reader

[Download the full ZIP](https://github.com/jordanbenjaminmitchell/bazaar-navigator/archive/refs/heads/main.zip) and extract it. Keep the files together. Launch `overlay.bat` with Windows PowerShell on Windows 10 or 11. For startup errors use `overlay-debug.bat`.

**Account risk.** Tempo [prohibits tools that inform gameplay or optimize boards](https://www.reddit.com/r/PlayTheBazaar/comments/1wh4m9c/the_company_stance_regarding_thirdparty/). This tool has no official approval. Use it for completed runs. The floating panel identifies visible art and estimates tiers. It does not rank live shop offers, simulate combat or control the game.

1. Choose your hero and Board or Shop. Set Slots to the width of the row in small spaces, including gaps. A medium takes two spaces and a large takes three.
2. In borderless mode, move the panel away from the cards. Focus The Bazaar, press **Ctrl+Alt+R**, and drag from the upper left to the lower right of the card frames. Include the borders and exclude the surrounding tray. Esc cancels.
3. Return focus to The Bazaar. The reader checks the selected area every 1.5 seconds while the game is active. It retains the last detected row if no matches are found. The separate Shop view never marks an offer as owned.
4. **Ctrl+Alt+P** pauses or resumes. While paused, correct names or tiers and add missed items. A question mark means the border is unclear. **Ctrl+Alt+D** toggles click-through. **Ctrl+Alt+S** toggles visibility. Close other overlays if shortcuts conflict.
5. After a run, click **Post-run review** in Board mode. The local HTML opens with an import prompt. Confirm to replace that hero's inventory and clear its pinned path. Set the day manually. Browser storage for the downloaded file is separate from GitHub Pages.

The desktop reader processes pixels locally. It saves window placement, hero and selection geometry under %LOCALAPPDATA%\\BazaarNavigator. It does not save screenshots. Recalibrate if the window size changes. The catalog is partial. Effects, overlapping tooltips and borders can cause mistakes. The Windows smoke test checks reference images and synthetic borders, not a running game.

## Credits

Unofficial fan project. Game and artwork © Tempo. Item and run references from [BazaarHub](https://bazaarhub.gg/) and [Bazaardex](https://www.bazaardex.com/). No affiliation with Tempo.

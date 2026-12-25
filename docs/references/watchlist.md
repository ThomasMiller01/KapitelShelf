# Watchlist

Track upcoming volumes of your favourite series, even if the new books are not yet part of your library. KapitelShelf checks for newly announced volumes and release dates automatically.

> ⚠️ The watchlist currently supports series whose books are stored in **Kindle** locations.

The watchlist page is organised by release date.

1. **Arriving Soon** - books releasing within the next 7 days.
2. **Coming Up** - books releasing within the next 30 days.
3. **Further Ahead** - announced volumes due after 30 days or without a confirmed date.
4. **Not yet announced** - series with no upcoming volume listed. This section appears only when needed.

From the watchlist you can open series pages, inspect all upcoming volumes and remove entries when you no longer need them.

![Watchlist Page](../.attachments/references/watchlist/watchlist_page.png)

Once a volume has been released, clicking on the series will open a menu. From there, you can either visit the external store page (as before) or directly add the released volume to your library in KapitelShelf.

![Released Volume Menu](../.attachments/references/watchlist/released_book_menu.png)

## Add or Remove a Series

1. Open the series you want to monitor.
2. Click the **Eye** icon to add it to the watchlist.

   ![Add series to watchlist](../.attachments/references/watchlist/add_to_watchlist_button.png)

3. Access the watchlist via the profile menu in the top-right corner.

   ![Go to watchlist](../.attachments/references/watchlist/go_to_watchlist.png)

If the watchlist button is missing, the series does not use a supported location. To remove a series from the watchlist, click the icon again: it becomes a crossed-out eye when the series is being tracked.

## Refresh the watchlist

Open the menu at the top right of the watchlist, select **Update now**, then confirm the update. KapitelShelf checks watched series across your installation, even when automatic updates are off. It skips series checked within the past hour. Larger watchlists can take an hour or more. You can leave the page while the check runs.

Automatic updates are disabled by default. Turn on **Automatic watchlist updates** in **Settings → Watchlist** to spread checks throughout the day. Adding a series also queues its first check while this setting is on. Turning the setting off lets a running check finish.

A green dot on the watchlist menu means a check is running. During an automatic check you can queue one manual update. **Update now** is disabled while the manual update runs. **Last updated** shows the most recent successful manual or automatic batch in **Finished Tasks**. When automatic updates are off, only manual updates count. Checking a newly added series does not change this time.

If a provider fails or asks KapitelShelf to wait, open [Finished Tasks](tasks.md) to see the failure reason or the earliest retry time when available. Previously found volumes stay visible, and other providers can still update their results.

<details>
<summary>How KapitelShelf spaces out watchlist requests</summary>

```mermaid
flowchart TD
    A["After a 15–45 minute wait when enabled"] --> B["Pick up to two oldest series due after 24 hours"]
    C["Update now"] --> D["Pick all series due after one hour"]
    E["Series added when enabled"] --> F["Check this series if due after 24 hours"]
    B --> G["Process each shared series once"]
    D --> G
    F --> G
    G --> H{"Provider waiting or already failed this run?"}
    H -->|Yes| I["Skip this provider and continue with others"]
    H -->|No| J["Reuse the series ID or look it up"]
    J --> K["Read the series listing"]
    K --> L["Fetch only new or stale book details"]
    L --> M["Merge useful results and keep previous data"]
    J -->|Blocked| N["Stop requests and honor Retry-After"]
    K -->|Blocked| N
    L -->|Blocked| N
    N --> I
```

- At startup and after each automatic run finishes, KapitelShelf picks a new wait of 15 to 45 minutes. Manual checks and checks of newly added series leave the automatic schedule unchanged.
- Amazon watchlist requests start at least one minute apart across all three kinds of checks.
- KapitelShelf requests up to 50 books from the first Amazon series page. Books on later pages may be missed.
- Only volumes after the latest one in your library are checked. Missing earlier volumes are skipped.
- Owned books and released watchlist volumes need no detail requests. Details for upcoming volumes and books with unknown dates are reused for seven days.
- After a block without a retry time, KapitelShelf waits an hour. **Update now** respects the same wait. Restarting KapitelShelf clears retry deadlines and finished task history.

</details>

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

Once a volume has been released, clicking on the series will open a menu. From there, you can either visit the external store page (as before) or directly add the released volume to your [library](./library-and-search.md#your-library) in KapitelShelf.

> ℹ️ The released volume then disappears from the watchlists of all profiles. It appears in all libraries that contain the series.

![Released Volume Menu](../.attachments/references/watchlist/released_book_menu.png)

## Add or Remove a Series

1. Open the series you want to monitor.
2. Click the **Eye** icon to add it to the watchlist.

   ![Add series to watchlist](../.attachments/references/watchlist/add_to_watchlist_button.png)

3. Access the watchlist via the profile menu in the top-right corner. On larger screens, you also find it in the sidebar. Both entries appear once your profile has added its first series, and disappear when no series is left.

   ![Go to watchlist](../.attachments/references/watchlist/go_to_watchlist.png)

If the watchlist button is missing, the series does not use a supported location. To remove a series from the watchlist, click the icon again: it becomes a crossed-out eye when the series is being tracked.

## Refresh the watchlist

Open the menu at the top right of the watchlist, select **Update now**, then confirm the update. KapitelShelf checks watched series across your installation, even when automatic updates are off. It skips series checked within the past hour. Larger watchlists can take an hour or more. You can leave the page while the check runs.

Automatic updates are disabled by default. Turn on **Automatic watchlist updates** in **Settings -> General -> Watchlist** to spread checks throughout the day. Adding a series also queues its first check while this setting is on. Turning the setting off lets a running check finish.

A green dot on the watchlist menu means a check is running. During an automatic check you can queue one manual update. **Update now** is disabled while the manual update runs. **Last updated** shows the most recent successful manual or automatic batch in **Finished Tasks**. When automatic updates are off, only manual updates count. Checking a newly added series does not change this time.

If a provider fails or asks KapitelShelf to wait, open [Finished Tasks](tasks.md) to see the failure reason or the earliest retry time when available. Previously found volumes stay visible, and other providers can still update their results.

### Limitations

- KapitelShelf waits between requests, so that Amazon does not block it. This is why updates can take a while.
- For very long series, only the first 50 books are checked.
- If Amazon blocks requests, KapitelShelf waits before it tries again, usually an hour. **Update now** does not skip this wait.

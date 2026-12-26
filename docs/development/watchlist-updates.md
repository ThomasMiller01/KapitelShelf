# Watchlist Updates

How KapitelShelf spaces out watchlist requests. For the user guide, see [Watchlist](../references/watchlist.md).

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
    K --> L["Fetch new or stale details for volumes after the latest owned one"]
    L --> M["Merge useful results and keep previous data"]
    J -->|Blocked| N["Stop requests and honor Retry-After"]
    K -->|Blocked| N
    L -->|Blocked| N
    N --> I
```

- At startup and after each automatic run finishes, KapitelShelf picks a new wait of 15 to 45 minutes. Manual checks and checks of newly added series leave the automatic schedule unchanged.
- Amazon watchlist requests start at least one minute apart across all three kinds of checks.
- KapitelShelf requests up to 50 books from the first Amazon series page. Books on later pages may be missed.
- Only volumes after the latest one in the library are checked. Missing earlier volumes are skipped. Listed books without a readable volume number are still fetched, since the book page may provide it.
- Owned books and released watchlist volumes need no detail requests. Details for upcoming volumes and books with unknown dates are reused for seven days.
- After a block without a retry time, KapitelShelf waits an hour. **Update now** respects the same wait. Restarting KapitelShelf clears retry deadlines and finished task history.

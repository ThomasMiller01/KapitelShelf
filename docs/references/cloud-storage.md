# Cloud Storage

KapitelShelf can import books directly from your cloud storage providers.

Open **Settings** > **Advanced** > **Cloud Storages**.

## Configure a New Cloud Provider

Before adding a storage, configure the provider you plan to use. The setup flow varies depending on the provider.

1. Click **Configure** for the desired provider.
2. Follow the on-screen instructions.

![Configure Cloud](../.attachments/references/cloud-storage/configure_cloud.png)

## Add Cloud Storage

Once configured, add your first storage instance.

1. Click **Add Storage**.
2. Complete the provider's authentication steps.
3. Sign in with the appropriate account.

![Add Cloud Storage](../.attachments/references/cloud-storage/add_cloud_storage.png)

## Configure the Storage Directory

After authentication, choose the directory KapitelShelf should synchronise.

1. Click **Select Directory**.
2. Select the directory to use.

![Configure Directory](../.attachments/references/cloud-storage/configure_directory.png)

## Choose Whose Libraries Receive the Books

New series from a cloud storage are added to the [libraries](./library-and-search.md#your-library) of one or more profiles. By default, this is the profile that adds the storage.

1. Open the cloud storage.
2. Click the pencil next to **Adds books to**.
3. Select at least one profile and click **Save**.

- New volumes appear automatically in all libraries that contain their series.
- The change only affects series that are new to the storage afterwards.
- If you remove a series from your library, the storage does not add it again, also not if it gets new volumes.
- If a book already exists with exactly the same file, its series is also added to these libraries.
- If all selected profiles are deleted, the storage still imports books, but they only appear under **All books**. The storage page then shows a warning.

## Initial Download

Once the directory is set, KapitelShelf launches a [task](./tasks.md) to download the cloud contents for the first time.

![Initial Download Task](../.attachments/references/cloud-storage/initial_download_task.png)

## Automatic Sync

KapitelShelf syncs with your cloud storage every 5 minutes.

Depending on the provider, either bi-directional or uni-directional sync is available.

> Supported backends for bi-directional sync are listed at <https://rclone.org/bisync/#supported-backends>.

![Sync Storages Task](../.attachments/references/cloud-storage/sync_storages_task.png)

### Bi-directional Sync

A bi-directional sync propagates changes from KapitelShelf to the cloud and vice versa, keeping both copies aligned.

> The `bisync` feature of `rclone` is currently in beta. If you prefer a one-way sync, see the next section.

### Uni-directional Sync

A uni-directional sync copies updates from the cloud into KapitelShelf.

## Cloud Storage Details

Click a cloud storage to open its detail page. It shows the provider, owner, directory and download status, and whether you have to authenticate again. You can sync, scan, re-authenticate or delete the storage there, and change its directory.

![Cloud Storage Details](../.attachments/references/cloud-storage/storage_details.png)

## See Which Books Are from a Cloud Storage

If the file of a book is from a cloud storage, its book page shows the provider below the tags, for example **OneDrive**. Click it to open the storage.

- Books that already exist get this link with the next scan, if the storage contains exactly the same file.
- If several storages contain the same file, the book stays linked to the first one.
- The link is removed if you upload a different file for the book or delete the storage. The book itself is kept.

## Resolve Failed Imports

After each sync, KapitelShelf scans the storage for new books. Files that could not be imported are listed on the detail page, newest first. This includes files whose book already exists with a different file. The series of such a book is only added to the libraries once you resolve the failed import. The number of failed imports is also shown on the Cloud Storages page.

If a file fails during a scan, you also get a notification. Open it and click **View Details** to go to the detail page.

Use the buttons above the list to switch between a table and a folder view. In the folder view, you can select all files of a folder at once. In both views, you can search by folder, file name and error. KapitelShelf remembers the selected view.

To resolve failed imports, select one or several files and choose an action:

| Action                 | Description                                                                                                                             |
| ---------------------- | --------------------------------------------------------------------------------------------------------------------------------------- |
| **Retry**              | Imports the files again as a [task](./tasks.md). Imported files disappear from the list, others stay with the new error.                |
| **Replace File**       | Deletes the current file of the existing book and uses this file instead. The book keeps its metadata.                                  |
| **Import as New Book** | Adds the file as a separate book, even if the book already exists.                                                                      |
| **Ignore**             | Hides files you don't want to import, such as duplicates. They stay in your cloud storage, and scans skip them unless they are changed. |

**Replace File** and **Import as New Book** are only available if the book already exists. **Replace File** also needs exactly one matching book that has a file or a different author. If you select several files, the action must fit all of them.

To bring ignored files back, turn on **Show ignored**, select them and click **Retry**.

If your cloud storage contains a book in several formats, for example as EPUB and PDF, only one of them is used. The others are ignored automatically, if they are in the same folder and have the same file name. To use another format, turn on **Show ignored**, select the file and click **Replace File**.

A book already exists if it has the same title, regardless of upper and lower case.

- If the existing book has no file yet, the file is added to it automatically, unless the authors differ.
- If the authors differ, the error shows both. Use **Replace File** if it is the same book, for example because the author is spelled differently, or **Import as New Book** if it is another book.
- If the existing book is marked as a physical or Kindle book, for example, it is never changed. Use **Import as New Book** instead.

You can also fix the file in your cloud storage. After the next sync and scan:

- a changed file is imported again.
- a deleted file disappears from the list.

> ℹ️ KapitelShelf doesn't retry failed imports on its own, unless the file is changed.

## Disable rclone bisync in Settings

Because `rclone bisync` remains in beta, KapitelShelf lets you disable it in favour of `rclone sync` for uni-directional behaviour.

Toggle the **Enable rclone bisync** option (see [Global Settings](./global-settings.md#cloud-storage)) to switch between bi-directional and uni-directional sync.

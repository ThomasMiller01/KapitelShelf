# FAQ

## Why is KapitelShelf only available on Android and not on iOS?

Creating an Android app that can be installed on real devices is **completely free**. However, creating an iOS app that can be installed on real devices requires enrollment in the [Apple Developer Program](https://developer.apple.com/programs/), **which costs $99 per year**.

Since KapitelShelf is an open-source project that I maintain in my free time, I cannot cover this reocurring cost. For that reason, only an Android app is currently provided (in addition to the web frontend).

> iOS users can still access the fully functional web frontend of KapitelShelf, which works on all modern browsers.

## Why do I need to create my own Microsoft Azure Application when using OneDrive?

When you connect OneDrive, Microsoft sends you back to your own KapitelShelf after the login. For security, Microsoft only allows addresses that were registered beforehand.

Everyone runs KapitelShelf at a different address, so there cannot be one application for all users. You have to register your own, with your own address.

KapitelShelf shows you the steps when you click **Configure** for OneDrive. See [Cloud Storage](./references/cloud-storage.md#configure-a-new-cloud-provider).

## Why can I add some series to the watchlist but not others?

Only series from **supported locations** can be added to the watchlist.  
This limitation exists because KapitelShelf needs to fetch information about upcoming volumes and their release dates from external sources.

Currently, the only supported location type is **Kindle (Amazon)**.  
To enable watchlist support for a Kindle series, make sure the **ASIN** (Amazon identifier) is set in the series location.

## I forgot my administrator password. What can I do?

See [Recover Administrator Access](./references/accounts.md#recover-administrator-access).

## Why does the Android app not connect to my KapitelShelf?

The app only works with an `https://` address and a certificate that your device trusts. See [HTTPS and Reverse Proxy](./https.md).

# Publishing in the Microsoft Store

The app is reserved in Partner Center as **Desk Tools Widgets**, Store ID `9NCM73KQDH6G`. The reservation lapses if
nothing is submitted within three months of 27 December 2026.

`identity.json` holds the values from **Product identity**:

| identity.json | Partner Center |
|---|---|
| `Name` | Package/Identity/Name |
| `Publisher` | Package/Identity/Publisher |
| `PublisherDisplayName` | Package/Properties/PublisherDisplayName |
| `DisplayName` | the reserved name, exactly |

1. Run `store\build.ps1`. It creates `dist\store\WorldClock.msix`.
2. Create a submission, upload the package, fill in the listing from `Listing\LISTING.md`, answer the age rating
   questions and submit.

For a later version raise `<Version>` in `WorldClock.csproj`, run `store\build.ps1` and submit the new package.
The package is not signed here, because Microsoft signs it after certification.

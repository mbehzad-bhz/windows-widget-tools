# Publishing in the Microsoft Store

1. Register as an individual developer at https://storedeveloper.microsoft.com.
2. In Partner Center choose **Apps and games > New product > MSIX or PWA app** and reserve a name.
   "World Clock" is probably taken; something like "World Clock Desk Widget" may be free.
3. Open **Product identity** and copy its values into `identity.json`:

   | identity.json | Partner Center |
   |---|---|
   | `Name` | Package/Identity/Name |
   | `Publisher` | Package/Identity/Publisher |
   | `PublisherDisplayName` | Package/Properties/PublisherDisplayName |
   | `DisplayName` | the reserved name, exactly |

4. Run `store\build.ps1`. It creates `dist\store\WorldClock.msix`.
5. Create a submission, upload the package, fill in the listing from `Listing\LISTING.md`, answer the age rating
   questions and submit.

For a later version raise `<Version>` in `WorldClock.csproj`, run `store\build.ps1` and submit the new package.
The package is not signed here, because Microsoft signs it after certification.

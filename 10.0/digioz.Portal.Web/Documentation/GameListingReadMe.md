# Game Listing and Search

A searchable game library with cover art, preview images, download and external links, genres, platforms, ratings and member reviews.

## Enabling the Feature

The feature is a plugin and is **disabled by default**. To enable it, go to **Admin > Plugins**, edit **Games** and check **Enabled**.

While it is disabled:

- The **Games** link is hidden from the left and top menus.
- `/Games` pages, including game submission, return "Not Found" to everyone except administrators, who can preview them.
- The admin pages stay available, so the catalog can be set up first.

## Pages

| URL | Access | Purpose |
|-----|--------|---------|
| `/Games` | Everyone | List games, search by title, filter by genre and platform |
| `/Games/Details/{id}` | Everyone | Game details, links, preview images, average rating and reviews |
| `/Games/Submit` | Signed-in members | Submit a game for approval |
| `/Games/Edit/{id}` | Listing owner | Edit your own listing |
| `/Admin/Game` | Administrator | Add, edit, approve and delete games |
| `/Admin/GameGenre` | Administrator | Manage genres |
| `/Admin/Platform` | Administrator | Manage platforms |
| `/Admin/GameReview` | Administrator | Search and remove reviews |

The list accepts the query parameters `search`, `genre`, `platform` and `pageNumber`, so filtered results can be bookmarked.

The **Games**, **Genres**, **Platforms** and **Reviews** tabs at the top of **Admin > Games** switch between the admin pages.

## Editing Listings

- Only the member who owns a listing, or an administrator, can edit it, including its images and links.
- Owners use the **Edit Listing** button on the details page. Saving hides the listing until an administrator approves it again.
- Administrators are sent to the admin editor, where they choose whether the game stays approved.
- Only administrators can delete a listing.
- If a listing changes while someone has its edit form open, saving is refused and they are asked to reload the page.

## Submissions and Approval

- Signed-in members submit games from the **Submit a Game** button on `/Games`.
- A submission stays hidden from the public list until an administrator approves it. Until then, only administrators and the submitter can open its details page, and it cannot be reviewed.
- Administrators approve from **Admin > Games** (use **Pending approval** to filter) or from the game's details page. To reject a submission, delete it.
- Approval applies to the version the administrator was shown. If the listing changed after the page was loaded, nothing is approved and the administrator is asked to check it again.
- Games added by an administrator are approved unless **Approved** is unchecked. Unchecking it on the edit page hides a game again.

## Payment and License Type

The add, submit and edit forms offer **Not specified**, **Free**, **Paid / Commercial**, **Paid / Patreon** and **Open Source**. The choice is shown on the list and details pages.

To add an option, add a new number to the `GameLicenseType` enum in `digioz.Portal.Bo` and give it a name in `ToDisplayName`. No database change is needed. Do not renumber existing options.

## Downloads and External Links

- A game can have up to 20 download links and 20 external links.
- Each download needs a label saying what it is for, such as "Windows" or "Mac". External link labels are optional.
- Addresses must start with `http://` or `https://`. Files are not uploaded to or checked by the portal, so review the links before approving a submission.

## Reviews

- Only signed-in members can post a review.
- Each member has one review per game. Posting again updates it.
- A review needs a rating from 1 to 5 and a comment of up to 2,000 characters.
- Members can delete their own review. Administrators can delete any review.
- Reviews show the member's profile display name, or "Member" if none is set.
- The details page shows 10 reviews at a time, newest first.

## Cover and Preview Images

- A game has one cover image and up to 8 preview images.
- JPG, PNG or WebP, up to 5 MB and 8000 x 8000 pixels each, and 25 MB per upload.
- Covers are resized to fit within 900 x 900 and previews within 1600 x 1600. Images are saved to `wwwroot/uploads/games/`.
- Camera rotation (EXIF orientation) is applied, and images are shown uncropped.

## Database

The `AddGameListingTables` migration creates the `Game`, `GameGenre`, `Platform`, `GameGenreMap`, `GamePlatform`, `GameLink`, `GameImage` and `Review` tables. It also adds some starter genres, platforms and games, a **Games** link in the left menu, and a disabled **Games** plugin record.

Deleting a user account deletes that user's reviews. Games the user added are kept.

## Deployment

1. Back up the database.
2. Deploy and start the application. Pending migrations are applied at startup.
3. Give the application's identity write access to `wwwroot/uploads/games/`.
4. Keep that folder between deployments. A publish that deletes extra files at the destination would remove uploaded images.
5. Remove or edit the starter games in `/Admin/Game` as needed.
6. Enable the **Games** plugin in **Admin > Plugins**.

Once enabled, the left menu link can be hidden or reordered in the admin **Menu** screen.

## Code Map

| Area | Location |
|------|----------|
| Entities and view models | `digioz.Portal.Bo` |
| Services | `digioz.Portal.Dal/Services` (`GameService`, `GameGenreService`, `PlatformService`, `ReviewService`) |
| Image storage | `digioz.Portal.Web/Services/GameImageStorage.cs` |
| Public pages | `digioz.Portal.Web/Pages/Games` |
| Admin pages | `digioz.Portal.Web/Areas/Admin/Pages` (`Game`, `GameGenre`, `Platform`, `GameReview`) |

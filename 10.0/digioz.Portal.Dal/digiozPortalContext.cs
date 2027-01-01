using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using digioz.Portal.Bo;
using System.Configuration;

#nullable disable

namespace digioz.Portal.Dal
{
    public static class ConnectionString
    {
        public static string Value { get; set; }
    }

    public partial class digiozPortalContext : DbContext
    {
        public digiozPortalContext()
        {
        }

        public digiozPortalContext(DbContextOptions<digiozPortalContext> options)
            : base(options)
        {
        }

        public virtual DbSet<Announcement> Announcements { get; set; }
        public virtual DbSet<AspNetRole> AspNetRoles { get; set; }
        public virtual DbSet<AspNetRoleClaim> AspNetRoleClaims { get; set; }
        public virtual DbSet<AspNetUser> AspNetUsers { get; set; }
        public virtual DbSet<AspNetUserClaim> AspNetUserClaims { get; set; }
        public virtual DbSet<AspNetUserLogin> AspNetUserLogins { get; set; }
        public virtual DbSet<AspNetUserRole> AspNetUserRoles { get; set; }
        public virtual DbSet<AspNetUserToken> AspNetUserTokens { get; set; }
        public virtual DbSet<Chat> Chats { get; set; }
        public virtual DbSet<Comment> Comments { get; set; }
        public virtual DbSet<CommentConfig> CommentConfigs { get; set; }
        public virtual DbSet<CommentLike> CommentLikes { get; set; }
        public virtual DbSet<Config> Configs { get; set; }
        public virtual DbSet<Game> Games { get; set; }
        public virtual DbSet<GameGenre> GameGenres { get; set; }
        public virtual DbSet<GameGenreMap> GameGenreMaps { get; set; }
        public virtual DbSet<GameImage> GameImages { get; set; }
        public virtual DbSet<GameLink> GameLinks { get; set; }
        public virtual DbSet<GamePlatform> GamePlatforms { get; set; }
        public virtual DbSet<Platform> Platforms { get; set; }
        public virtual DbSet<Review> Reviews { get; set; }
        public virtual DbSet<Link> Links { get; set; }
        public virtual DbSet<LinkCategory> LinkCategories { get; set; }
        public virtual DbSet<Log> Logs { get; set; }
        public virtual DbSet<MailingList> MailingLists { get; set; }
        public virtual DbSet<MailingListCampaign> MailingListCampaigns { get; set; }
        public virtual DbSet<MailingListCampaignRelation> MailingListCampaignRelations { get; set; }
        public virtual DbSet<MailingListSubscriber> MailingListSubscribers { get; set; }
        public virtual DbSet<MailingListSubscriberRelation> MailingListSubscriberRelations { get; set; }
        public virtual DbSet<Menu> Menus { get; set; }
        public virtual DbSet<Module> Modules { get; set; }
        public virtual DbSet<Order> Orders { get; set; }
        public virtual DbSet<OrderDetail> OrderDetails { get; set; }
        public virtual DbSet<Page> Pages { get; set; }
        public virtual DbSet<Picture> Pictures { get; set; }
        public virtual DbSet<PictureAlbum> PictureAlbums { get; set; }
        public virtual DbSet<Plugin> Plugins { get; set; }
        public virtual DbSet<Poll> Polls { get; set; }
        public virtual DbSet<PollAnswer> PollAnswers { get; set; }
        public virtual DbSet<PollUsersVote> PollUsersVotes { get; set; }
        public virtual DbSet<PollVote> PollVotes { get; set; }
        public virtual DbSet<PrivateMessage> PrivateMessages { get; set; }
        public virtual DbSet<Product> Products { get; set; }
        public virtual DbSet<ProductCategory> ProductCategories { get; set; }
        public virtual DbSet<ProductOption> ProductOptions { get; set; }
        public virtual DbSet<Profile> Profiles { get; set; }
        public virtual DbSet<Rss> Rsses { get; set; }
        public virtual DbSet<ShoppingCart> ShoppingCarts { get; set; }
        public virtual DbSet<SlideShow> SlideShows { get; set; }
        public virtual DbSet<Video> Videos { get; set; }
        public virtual DbSet<VideoAlbum> VideoAlbums { get; set; }
        public virtual DbSet<VisitorInfo> VisitorInfos { get; set; }
        public virtual DbSet<VisitorSession> VisitorSessions { get; set; }
        public virtual DbSet<Zone> Zones { get; set; }
        public virtual DbSet<Theme> Themes { get; set; }
        public virtual DbSet<BannedIpTracking> BannedIpTrackings { get; set; }
        public virtual DbSet<BannedIp> BannedIps { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer(ConnectionString.Value);
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Announcement>(entity =>
            {
                entity.ToTable("Announcement");

                entity.Property(e => e.UserId).HasMaxLength(128);
            });

            modelBuilder.Entity<AspNetRole>(entity =>
            {
                entity.HasIndex(e => e.NormalizedName, "RoleNameIndex")
                    .IsUnique()
                    .HasFilter("([NormalizedName] IS NOT NULL)");

                entity.Property(e => e.Name).HasMaxLength(256);

                entity.Property(e => e.NormalizedName).HasMaxLength(256);
            });

            modelBuilder.Entity<AspNetRoleClaim>(entity =>
            {
                entity.HasIndex(e => e.RoleId, "IX_AspNetRoleClaims_RoleId");

                entity.Property(e => e.RoleId).IsRequired();

                entity.HasOne(d => d.Role)
                    .WithMany(p => p.AspNetRoleClaims)
                    .HasForeignKey(d => d.RoleId);
            });

            modelBuilder.Entity<AspNetUser>(entity =>
            {
                entity.HasIndex(e => e.NormalizedEmail, "EmailIndex");

                entity.HasIndex(e => e.NormalizedUserName, "UserNameIndex")
                    .IsUnique()
                    .HasFilter("([NormalizedUserName] IS NOT NULL)");

                entity.Property(e => e.Email).HasMaxLength(256);

                entity.Property(e => e.NormalizedEmail).HasMaxLength(256);

                entity.Property(e => e.NormalizedUserName).HasMaxLength(256);

                entity.Property(e => e.UserName).HasMaxLength(256);
            });

            modelBuilder.Entity<AspNetUserClaim>(entity =>
            {
                entity.HasIndex(e => e.UserId, "IX_AspNetUserClaims_UserId");

                entity.Property(e => e.UserId).IsRequired();

                entity.HasOne(d => d.User)
                    .WithMany(p => p.AspNetUserClaims)
                    .HasForeignKey(d => d.UserId);
            });

            modelBuilder.Entity<AspNetUserLogin>(entity =>
            {
                entity.HasKey(e => new { e.LoginProvider, e.ProviderKey });

                entity.HasIndex(e => e.UserId, "IX_AspNetUserLogins_UserId");

                entity.Property(e => e.LoginProvider).HasMaxLength(128);

                entity.Property(e => e.ProviderKey).HasMaxLength(128);

                entity.Property(e => e.UserId).IsRequired();

                entity.HasOne(d => d.User)
                    .WithMany(p => p.AspNetUserLogins)
                    .HasForeignKey(d => d.UserId);
            });

            modelBuilder.Entity<AspNetUserRole>(entity =>
            {
                entity.HasKey(e => new { e.UserId, e.RoleId });

                entity.HasIndex(e => e.RoleId, "IX_AspNetUserRoles_RoleId");

                entity.HasOne(d => d.Role)
                    .WithMany(p => p.AspNetUserRoles)
                    .HasForeignKey(d => d.RoleId);

                entity.HasOne(d => d.User)
                    .WithMany(p => p.AspNetUserRoles)
                    .HasForeignKey(d => d.UserId);
            });

            modelBuilder.Entity<AspNetUserToken>(entity =>
            {
                entity.HasKey(e => new { e.UserId, e.LoginProvider, e.Name });

                entity.Property(e => e.LoginProvider).HasMaxLength(128);

                entity.Property(e => e.Name).HasMaxLength(128);

                entity.HasOne(d => d.User)
                    .WithMany(p => p.AspNetUserTokens)
                    .HasForeignKey(d => d.UserId);
            });

            modelBuilder.Entity<Chat>(entity =>
            {
                entity.ToTable("Chat");

                entity.Property(e => e.UserId).HasMaxLength(128);
            });

            modelBuilder.Entity<Comment>(entity =>
            {
                entity.ToTable("Comment");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.ParentId).HasMaxLength(128);

                entity.Property(e => e.UserId).HasMaxLength(128);

                entity.Property(e => e.Visible)
                    .HasDefaultValue(false);

                entity.Property(e => e.Approved)
                    .HasDefaultValue(false);
            });

            modelBuilder.Entity<CommentConfig>(entity =>
            {
                entity.ToTable("CommentConfig");

                entity.Property(e => e.Id).HasMaxLength(128);
            });

            modelBuilder.Entity<CommentLike>(entity =>
            {
                entity.ToTable("CommentLike");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.CommentId).HasMaxLength(128);

                entity.Property(e => e.UserId).HasMaxLength(128);
            });

            modelBuilder.Entity<Config>(entity =>
            {
                entity.ToTable("Config");

                entity.Property(e => e.Id).HasMaxLength(128);
            });

            modelBuilder.Entity<Link>(entity =>
            {
                entity.ToTable("Link");

                entity.Property(e => e.Approved)
                    .HasDefaultValue(false);
            });

            modelBuilder.Entity<LinkCategory>(entity =>
            {
                entity.ToTable("LinkCategory");
            });

            modelBuilder.Entity<Log>(entity =>
            {
                entity.ToTable("Log");

                entity.HasIndex(e => new { e.Timestamp, e.Id }, "IX_Log_Timestamp")
                    .IsDescending();
            });

            modelBuilder.Entity<MailingList>(entity =>
            {
                entity.ToTable("MailingList");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.Address).IsRequired();

                entity.Property(e => e.DefaultEmailFrom).IsRequired();

                entity.Property(e => e.DefaultFromName).IsRequired();

                entity.Property(e => e.Description).IsRequired();

                entity.Property(e => e.Name).IsRequired();
            });

            modelBuilder.Entity<MailingListCampaign>(entity =>
            {
                entity.ToTable("MailingListCampaign");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.Banner).HasMaxLength(255);

                entity.Property(e => e.Body).IsRequired();

                entity.Property(e => e.FromEmail)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.FromName)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasMaxLength(255);

                entity.Property(e => e.Subject)
                    .IsRequired()
                    .HasMaxLength(255);

                entity.Property(e => e.Summary)
                    .IsRequired()
                    .HasMaxLength(255);
            });

            modelBuilder.Entity<MailingListCampaignRelation>(entity =>
            {
                entity.ToTable("MailingListCampaignRelation");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.MailingListCampaignId)
                    .IsRequired()
                    .HasMaxLength(128);

                entity.Property(e => e.MailingListId)
                    .IsRequired()
                    .HasMaxLength(128);
            });

            modelBuilder.Entity<MailingListSubscriber>(entity =>
            {
                entity.ToTable("MailingListSubscriber");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.Email)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.FirstName)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.LastName)
                    .IsRequired()
                    .HasMaxLength(50);
            });

            modelBuilder.Entity<MailingListSubscriberRelation>(entity =>
            {
                entity.ToTable("MailingListSubscriberRelation");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.MailingListId)
                    .IsRequired()
                    .HasMaxLength(128);

                entity.Property(e => e.MailingListSubscriberId)
                    .IsRequired()
                    .HasMaxLength(128);
            });

            modelBuilder.Entity<Menu>(entity =>
            {
                entity.ToTable("Menu");

                entity.Property(e => e.Action).HasMaxLength(50);

                entity.Property(e => e.Controller).HasMaxLength(50);

                entity.Property(e => e.Location)
                    .IsRequired()
                    .HasMaxLength(255);

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasMaxLength(255);

                entity.Property(e => e.UserId).HasMaxLength(128);
            });

            modelBuilder.Entity<Module>(entity =>
            {
                entity.ToTable("Module");

                entity.Property(e => e.Body).HasMaxLength(50);

                entity.Property(e => e.Location).HasMaxLength(255);

                entity.Property(e => e.Title).HasMaxLength(50);

                entity.Property(e => e.UserId).HasMaxLength(128);
            });

            modelBuilder.Entity<Order>(entity =>
            {
                entity.ToTable("Order");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.BillingAddress)
                    .IsRequired()
                    .HasMaxLength(70);

                entity.Property(e => e.BillingAddress2).HasMaxLength(70);

                entity.Property(e => e.BillingCity)
                    .IsRequired()
                    .HasMaxLength(40);

                entity.Property(e => e.BillingCountry)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.BillingState).HasMaxLength(40);

                entity.Property(e => e.BillingZip)
                    .IsRequired()
                    .HasMaxLength(30);

                entity.Property(e => e.Ccamount)
                    .HasColumnType("decimal(18, 2)")
                    .HasColumnName("CCAmount");

                entity.Property(e => e.CccardCode)
                    .HasMaxLength(10)
                    .HasColumnName("CCCardCode");

                entity.Property(e => e.Ccexp)
                    .HasMaxLength(10)
                    .HasColumnName("CCExp");

                entity.Property(e => e.Ccnumber)
                    .HasMaxLength(100)
                    .HasColumnName("CCNumber");

                entity.Property(e => e.Email)
                    .IsRequired()
                    .HasMaxLength(255);

                entity.Property(e => e.FirstName)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.InvoiceNumber).HasMaxLength(20);

                entity.Property(e => e.LastName)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.Phone).HasMaxLength(30);

                entity.Property(e => e.ShippingAddress)
                    .IsRequired()
                    .HasMaxLength(70);

                entity.Property(e => e.ShippingAddress2).HasMaxLength(70);

                entity.Property(e => e.ShippingCity)
                    .IsRequired()
                    .HasMaxLength(40);

                entity.Property(e => e.ShippingCountry)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.ShippingState).HasMaxLength(40);

                entity.Property(e => e.ShippingZip)
                    .IsRequired()
                    .HasMaxLength(30);

                entity.Property(e => e.Total).HasColumnType("decimal(18, 2)");

                entity.Property(e => e.TrxAuthorizationCode).HasMaxLength(100);

                entity.Property(e => e.TrxResponseCode).HasMaxLength(10);

                entity.Property(e => e.UserId).HasMaxLength(128);
            });

            modelBuilder.Entity<OrderDetail>(entity =>
            {
                entity.ToTable("OrderDetail");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.Color).HasMaxLength(50);

                entity.Property(e => e.MaterialType).HasMaxLength(50);

                entity.Property(e => e.OrderId).HasMaxLength(128);

                entity.Property(e => e.ProductId).HasMaxLength(128);

                entity.Property(e => e.Size).HasMaxLength(50);

                entity.Property(e => e.UnitPrice).HasColumnType("decimal(18, 2)");
            });

            modelBuilder.Entity<Page>(entity =>
            {
                entity.ToTable("Page");

                entity.Property(e => e.UserId).HasMaxLength(128);
            });

            modelBuilder.Entity<Picture>(entity =>
            {
                entity.ToTable("Picture");

                entity.Property(e => e.AlbumId).HasMaxLength(128);

                entity.Property(e => e.UserId).HasMaxLength(128);
            });

            modelBuilder.Entity<PictureAlbum>(entity =>
            {
                entity.ToTable("PictureAlbum");

                entity.Property(e => e.Name).IsRequired();
            });

            modelBuilder.Entity<Plugin>(entity =>
            {
                entity.ToTable("Plugin");

                entity.Property(e => e.Name).IsRequired();
            });

            modelBuilder.Entity<Poll>(entity =>
            {
                entity.ToTable("Poll");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.UserId).HasMaxLength(128);

                entity.Property(e => e.Visible)
                    .HasDefaultValue(false);

                entity.Property(e => e.Approved)
                    .HasDefaultValue(false);
            });

            modelBuilder.Entity<PollAnswer>(entity =>
            {
                entity.ToTable("PollAnswer");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.PollId)
                    .IsRequired()
                    .HasMaxLength(128);
            });

            modelBuilder.Entity<PollUsersVote>(entity =>
            {
                entity.ToTable("PollUsersVote");

                entity.Property(e => e.PollId)
                    .IsRequired()
                    .HasMaxLength(128);

                entity.Property(e => e.UserId)
                    .IsRequired()
                    .HasMaxLength(128);
            });

            modelBuilder.Entity<PollVote>(entity =>
            {
                entity.ToTable("PollVote");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.PollAnswerId)
                    .IsRequired()
                    .HasMaxLength(128);

                entity.Property(e => e.UserId)
                    .IsRequired()
                    .HasMaxLength(128);
            });

            modelBuilder.Entity<PrivateMessage>(entity =>
            {
                entity.ToTable("PrivateMessage");
                // entity.Property(e => e.Id).HasMaxLength(128);
                entity.Property(e => e.FromId).HasMaxLength(128);
                entity.Property(e => e.FromIp).HasMaxLength(64);
                entity.Property(e => e.ToId).HasMaxLength(128);
                entity.Property(e => e.Subject).HasMaxLength(255);
                // ParentId relationship (self-referencing)
                entity.HasOne<PrivateMessage>()
                      .WithMany()
                      .HasForeignKey(pm => pm.ParentId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Product>(entity =>
            {
                entity.ToTable("Product");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.Colors).HasMaxLength(50);

                entity.Property(e => e.Cost).HasColumnType("decimal(18, 2)");

                entity.Property(e => e.Dimensions).HasMaxLength(50);

                entity.Property(e => e.Image).HasMaxLength(50);

                entity.Property(e => e.Make).HasMaxLength(50);

                entity.Property(e => e.MaterialType).HasMaxLength(50);

                entity.Property(e => e.Model).HasMaxLength(50);

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.PartNumber).HasMaxLength(50);

                entity.Property(e => e.Price).HasColumnType("decimal(18, 2)");

                entity.Property(e => e.ProductCategoryId).HasMaxLength(128);

                entity.Property(e => e.ShortDescription).HasMaxLength(255);

                entity.Property(e => e.Sizes).HasMaxLength(50);

                entity.Property(e => e.Sku).HasMaxLength(50);

                entity.Property(e => e.Weight).HasMaxLength(20);
            });

            modelBuilder.Entity<ProductCategory>(entity =>
            {
                entity.ToTable("ProductCategory");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasMaxLength(100);
            });

            modelBuilder.Entity<ProductOption>(entity =>
            {
                entity.ToTable("ProductOption");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.OptionType).HasMaxLength(50);

                entity.Property(e => e.OptionValue).HasMaxLength(50);

                entity.Property(e => e.ProductId).HasMaxLength(128);
            });

            modelBuilder.Entity<Profile>(entity =>
            {
                entity.ToTable("Profile");

                entity.HasIndex(e => e.DisplayName, "IX_Profile_DisplayName")
                    .IsUnique()
                    .HasFilter("[DisplayName] IS NOT NULL");

                entity.Property(e => e.DisplayName).HasMaxLength(50);

                entity.Property(e => e.Avatar).HasMaxLength(50);

                entity.Property(e => e.City).HasMaxLength(50);

                entity.Property(e => e.Country).HasMaxLength(50);

                entity.Property(e => e.Email).HasMaxLength(255);

                entity.Property(e => e.FirstName).HasMaxLength(50);

                entity.Property(e => e.LastName).HasMaxLength(50);

                entity.Property(e => e.MiddleName).HasMaxLength(50);

                entity.Property(e => e.Signature).HasMaxLength(255);

                entity.Property(e => e.State).HasMaxLength(50);

                entity.Property(e => e.UserId).HasMaxLength(128);

                entity.Property(e => e.Zip).HasMaxLength(20);

                // Foreign key relationship with Theme
                entity.HasOne(d => d.Theme)
                    .WithMany()
                    .HasForeignKey(d => d.ThemeId)
                    .IsRequired(false);
            });

            modelBuilder.Entity<Rss>(entity =>
            {
                entity.ToTable("Rss");

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasMaxLength(128);

                entity.Property(e => e.Url).IsRequired();
            });

            modelBuilder.Entity<ShoppingCart>(entity =>
            {
                entity.ToTable("ShoppingCart");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.Color).HasMaxLength(50);

                entity.Property(e => e.MaterialType).HasMaxLength(50);

                entity.Property(e => e.ProductId).HasMaxLength(128);

                entity.Property(e => e.UserId).HasMaxLength(128);
            });

            modelBuilder.Entity<SlideShow>(entity =>
            {
                entity.ToTable("SlideShow");

                entity.Property(e => e.Id).HasMaxLength(128);

                entity.Property(e => e.Description).HasMaxLength(128);

                entity.Property(e => e.Image).HasMaxLength(128);
            });

            modelBuilder.Entity<Video>(entity =>
            {
                entity.ToTable("Video");

                entity.Property(e => e.AlbumId).HasMaxLength(128);

                entity.Property(e => e.UserId).HasMaxLength(128);
            });

            modelBuilder.Entity<VideoAlbum>(entity =>
            {
                entity.ToTable("VideoAlbum");

                entity.Property(e => e.Name).IsRequired();
            });

            modelBuilder.Entity<VisitorInfo>(entity =>
            {
                entity.ToTable("VisitorInfo");

                entity.HasIndex(e => new { e.Timestamp, e.Id }, "IX_VisitorInfo_Timestamp")
                    .IsDescending()
                    .IncludeProperties(e => new { e.SessionId, e.IpAddress });

                entity.Property(e => e.IpAddress).HasMaxLength(64);

                entity.Property(e => e.Platform).HasMaxLength(25);

                entity.Property(e => e.UserLanguage).HasMaxLength(25);

                entity.Property(e => e.SessionId).HasMaxLength(128);
            });

            modelBuilder.Entity<VisitorSession>(entity =>
            {
                entity.ToTable("VisitorSession");

                entity.HasIndex(e => e.SessionId, "IX_VisitorSession_SessionId");

                entity.HasIndex(e => new { e.DateModified, e.Id }, "IX_VisitorSession_DateModified")
                    .IsDescending();

                entity.Property(e => e.SessionId).HasMaxLength(128);

                entity.Property(e => e.IpAddress).HasMaxLength(64);

                entity.Property(e => e.Username).HasMaxLength(255);

                // Configure the relationship to Profile
                entity.HasOne(d => d.Profile)
                    .WithMany()
                    .HasForeignKey(d => d.Username)
                    .HasPrincipalKey(p => p.UserId)
                    .IsRequired(false);
            });

            modelBuilder.Entity<Zone>(entity =>
            {
                entity.ToTable("Zone");

                entity.Property(e => e.Name).IsRequired();

                entity.Property(e => e.Body).IsRequired();
            });

            modelBuilder.Entity<Theme>(entity =>
            {
                entity.ToTable("Theme");

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasMaxLength(255);

                entity.Property(e => e.Body).IsRequired();

                entity.Property(e => e.CreateDate).IsRequired();

                entity.Property(e => e.IsDefault).IsRequired();
            });

            modelBuilder.Entity<BannedIpTracking>(entity =>
            {
                entity.ToTable("BannedIpTracking");

                entity.Property(e => e.IpAddress)
                    .IsRequired()
                    .HasMaxLength(64);

                entity.Property(e => e.RequestPath)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(e => e.RequestType)
                    .IsRequired()
                    .HasMaxLength(50)
                    .HasDefaultValue("General");

                entity.Property(e => e.Email)
                    .HasMaxLength(256);

                entity.Property(e => e.UserAgent)
                    .HasMaxLength(500);

                // Indexes for query performance
                entity.HasIndex(e => new { e.IpAddress, e.Timestamp })
                    .HasDatabaseName("IX_BannedIpTracking_IpAddress_Timestamp");

                entity.HasIndex(e => new { e.Email, e.Timestamp })
                    .HasDatabaseName("IX_BannedIpTracking_Email_Timestamp")
                    .HasFilter("[Email] IS NOT NULL");

                entity.HasIndex(e => e.Timestamp)
                    .HasDatabaseName("IX_BannedIpTracking_Timestamp");
            });

            modelBuilder.Entity<BannedIp>(entity =>
            {
                entity.ToTable("BannedIp");

                entity.Property(e => e.IpAddress)
                    .IsRequired()
                    .HasMaxLength(64);

                entity.Property(e => e.Reason)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(e => e.BanCount)
                    .IsRequired()
                    .HasDefaultValue(1);

                entity.Property(e => e.CreatedDate)
                    .IsRequired()
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(e => e.UserAgent)
                    .HasMaxLength(500);

                entity.Property(e => e.AttemptedEmail)
                    .HasMaxLength(256);

                // Indexes for query performance
                entity.HasIndex(e => e.IpAddress)
                    .HasDatabaseName("IX_BannedIp_IpAddress");

                entity.HasIndex(e => e.BanExpiry)
                    .HasDatabaseName("IX_BannedIp_BanExpiry");
            });

            modelBuilder.Entity<Game>(entity =>
            {
                entity.ToTable("Game");

                entity.Property(e => e.Title)
                    .IsRequired()
                    .HasMaxLength(150);

                entity.Property(e => e.CoverImageUrl)
                    .HasMaxLength(500);

                entity.Property(e => e.UserId)
                    .HasMaxLength(450);

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                // Stops an approval or edit from overwriting a change saved after the game was read.
                entity.Property(e => e.UpdatedAt)
                    .IsConcurrencyToken();

                entity.HasIndex(e => e.Title)
                    .HasDatabaseName("IX_Game_Title");

                entity.HasIndex(e => e.UserId)
                    .HasDatabaseName("IX_Game_UserId");
            });

            modelBuilder.Entity<GameGenre>(entity =>
            {
                entity.ToTable("GameGenre");

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.HasIndex(e => e.Name)
                    .IsUnique()
                    .HasDatabaseName("UQ_GameGenre_Name");
            });

            modelBuilder.Entity<Platform>(entity =>
            {
                entity.ToTable("Platform");

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.HasIndex(e => e.Name)
                    .IsUnique()
                    .HasDatabaseName("UQ_Platform_Name");
            });

            modelBuilder.Entity<GameLink>(entity =>
            {
                entity.ToTable("GameLink");

                entity.Property(e => e.Label)
                    .HasMaxLength(GameLink.MaxLabelLength);

                entity.Property(e => e.Url)
                    .IsRequired()
                    .HasMaxLength(GameLink.MaxUrlLength);

                entity.HasIndex(e => e.GameId)
                    .HasDatabaseName("IX_GameLink_GameId");

                entity.HasOne(e => e.Game)
                    .WithMany(g => g.Links)
                    .HasForeignKey(e => e.GameId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<GameImage>(entity =>
            {
                entity.ToTable("GameImage");

                entity.Property(e => e.ImageUrl)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.HasIndex(e => e.GameId)
                    .HasDatabaseName("IX_GameImage_GameId");

                entity.HasOne(e => e.Game)
                    .WithMany(g => g.Images)
                    .HasForeignKey(e => e.GameId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<GameGenreMap>(entity =>
            {
                entity.ToTable("GameGenreMap");

                entity.HasKey(e => new { e.GameId, e.GameGenreId });

                entity.HasOne(e => e.Game)
                    .WithMany(g => g.GameGenreMaps)
                    .HasForeignKey(e => e.GameId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.GameGenre)
                    .WithMany(g => g.GameGenreMaps)
                    .HasForeignKey(e => e.GameGenreId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<GamePlatform>(entity =>
            {
                entity.ToTable("GamePlatform");

                entity.HasKey(e => new { e.GameId, e.PlatformId });

                entity.HasOne(e => e.Game)
                    .WithMany(g => g.GamePlatforms)
                    .HasForeignKey(e => e.GameId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Platform)
                    .WithMany(p => p.GamePlatforms)
                    .HasForeignKey(e => e.PlatformId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Review>(entity =>
            {
                entity.ToTable("Review", t => t.HasCheckConstraint("CK_Review_Rating", "[Rating] BETWEEN 1 AND 5"));

                entity.Property(e => e.UserId)
                    .IsRequired()
                    .HasMaxLength(450);

                entity.Property(e => e.Comment)
                    .HasMaxLength(Review.MaxCommentLength);

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(e => e.Game)
                    .WithMany(g => g.Reviews)
                    .HasForeignKey(e => e.GameId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => new { e.GameId, e.UserId })
                    .IsUnique()
                    .HasDatabaseName("UQ_Review_GameId_UserId");
            });

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    }
}

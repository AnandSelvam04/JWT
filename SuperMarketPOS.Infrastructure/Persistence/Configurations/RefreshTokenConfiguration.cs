using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SuperMarketPOS.Model.Auth;

namespace SuperMarketPOS.Infrastructure.Persistence.Configurations
{
    public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
    {
        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            builder.ToTable("auth_refresh_tokens");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                   .HasColumnName("id");

            builder.Property(x => x.UserId)
                   .HasColumnName("user_id")
                   .IsRequired();

            builder.Property(x => x.Token)
                   .HasColumnName("refresh_token")
                   .IsRequired();

            builder.Property(x => x.ExpiresAt)
                   .HasColumnName("expires_at")
                   .IsRequired();

            builder.Property(x => x.IsRevoked)
                   .HasColumnName("is_revoked")
                   .HasDefaultValue(false);

            builder.Property(x => x.CreatedAt)
                   .HasColumnName("created_at")
                   .IsRequired();

            builder.HasIndex(x => x.Token)
                   .IsUnique();

            builder.HasIndex(x => x.UserId);
        }
    }
}

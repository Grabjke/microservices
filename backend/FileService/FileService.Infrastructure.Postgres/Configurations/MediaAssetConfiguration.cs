using System.Text.Json;
using FileService.Domain;
using FileService.Domain.Assets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FileService.Infrastructure.Postgres.Configurations;

public class MediaAssetConfiguration : IEntityTypeConfiguration<MediaAsset>
{
    public void Configure(EntityTypeBuilder<MediaAsset> builder)
    {
        builder.ToTable("media_assets");
        builder.HasKey(x => x.Id);
        
        builder.HasDiscriminator<string>("asset_type")
            .HasValue<VideoAsset>("video")
            .HasValue<PreviewAsset>("preview");
        
        builder.OwnsOne(m => m.MediaData, mb =>
        {
            mb.ToJson("media_data");
    
            mb.OwnsOne(md => md.ContentType, cb =>
            {
                cb.Property(x => x.Category).HasConversion<string>().HasColumnName("category");
                cb.Property(x => x.Value).HasColumnName("value");
            });

            mb.OwnsOne(md => md.FileName, fb =>
            {
                fb.Property(x => x.Extension).HasColumnName("extension");
                fb.Property(x => x.Name).HasColumnName("name");
            });

            mb.Property(md => md.Size).HasColumnName("size");
            mb.Property(md => md.ExpectedChunksCount).HasColumnName("expected_chunks_count");
        });
        
        builder.Property(m=>m.Id).HasColumnName("id");

        builder.Property(x => x.Status).HasConversion<string>();
        
        builder.Property(x=>x.AssetType).HasConversion<string>();
        
        builder.Property(x=>x.CreatedAt).HasColumnName("created_at");
        builder.Property(x=>x.UpdatedAt).HasColumnName("updated_at");
        
        builder.Property(x => x.Key)
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<StorageKey>(v, (JsonSerializerOptions?)null)!)
            .HasColumnName("raw_key")
            .HasColumnType("jsonb");
        
        builder.OwnsOne(m => m.Owner, ob =>
        {
            ob.Property(o => o.Context).HasColumnName("owner_context").HasMaxLength(50);
            ob.Property(o => o.EntityId).HasColumnName("owner_entity_id");
        });

        builder.HasIndex(x => new
        {
            x.Status,
            x.CreatedAt
        });
    }
}
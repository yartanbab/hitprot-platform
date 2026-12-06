using Apya.Platform.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Apya.Platform.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// Yalnız veri: yıllık proje kapasitesi (23) ve uzmanlık alanları (24) açıklamaları eşleştirmede
    /// kullanıldıklarını söylüyordu, kullanılmıyorlar (2026-12-06). Host metni düzenlediyse dokunulmaz.
    /// Şema değişmez.
    /// </summary>
    public partial class Fix_FirmParameterMatchClaims : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            FirmParameterDescriptionFix.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            FirmParameterDescriptionFix.Down(migrationBuilder);
        }
    }
}

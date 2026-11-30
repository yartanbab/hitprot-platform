using Apya.Platform.EntityFrameworkCore;
using Apya.Platform.Grants;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Apya.Platform.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// Yalnız veri: ortaklıklar (38) ve dış projeler (39) belgeden de okunabilir (Faz 5a, kararlar 2026-11-30).
    /// Gelecek projeler (40) ve stratejik hedefler (41) yalnız elle kalır. Şema değişmez.
    /// </summary>
    public partial class Allow_DocumentRecordLists : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            FirmParameterSourceUpdate.Set(migrationBuilder, FirmParameterSource.Kullanici | FirmParameterSource.BelgeAi, 38, 39);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            FirmParameterSourceUpdate.Set(migrationBuilder, FirmParameterSource.Kullanici, 38, 39);
        }
    }
}

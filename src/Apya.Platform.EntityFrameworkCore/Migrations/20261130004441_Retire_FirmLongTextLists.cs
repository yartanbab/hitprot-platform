using Apya.Platform.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Apya.Platform.Migrations
{
    /// <summary>
    /// Yalnız veri: kayıt listesine çevrilen dört serbest metin tanımı kullanımdan kalkar
    /// (bkz. FirmParameterListRetirement). Yeni liste tanımları tohumdan gelir.
    /// </summary>
    public partial class Retire_FirmLongTextLists : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            FirmParameterListRetirement.Apply(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            FirmParameterListRetirement.Revert(migrationBuilder);
        }
    }
}

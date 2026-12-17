using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LibraryCatalog.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Authors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    BirthYear = table.Column<int>(type: "int", nullable: true),
                    Biography = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Authors", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Books",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    AuthorId = table.Column<int>(type: "int", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Isbn = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Genre = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Copies = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Books", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Books_Authors_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "Authors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Authors",
                columns: new[] { "Id", "Biography", "BirthYear", "Country", "Name" },
                values: new object[,]
                {
                    { 1, "Поет, прозаїк, художник; основоположник нової української літератури.", 1814, "Україна", "Тарас Шевченко" },
                    { 2, "Поетеса й драматургиня, авторка «Лісової пісні» та драматичних поем.", 1871, "Україна", "Леся Українка" },
                    { 3, "Письменник, поет, перекладач, учений і громадський діяч.", 1856, "Україна", "Іван Франко" },
                    { 4, "Прозаїк-імпресіоніст, майстер психологічної новели.", 1864, "Україна", "Михайло Коцюбинський" },
                    { 5, "Поетеса, авторка історичного роману у віршах «Маруся Чурай».", 1930, "Україна", "Ліна Костенко" },
                    { 6, "Поет, прозаїк, перекладач; романи про Схід України.", 1974, "Україна", "Сергій Жадан" }
                });

            migrationBuilder.InsertData(
                table: "Books",
                columns: new[] { "Id", "AuthorId", "Copies", "Description", "Genre", "Isbn", "Title", "Year" },
                values: new object[,]
                {
                    { 1, 1, 5, "Збірка поезій, що стала символом української літератури.", "Поезія", "9789660310001", "Кобзар", 2019 },
                    { 2, 1, 0, "Історико-героїчна поема про Коліївщину.", "Поема", "9789661010375", "Гайдамаки", 2014 },
                    { 3, 1, 2, "Поема про трагічну долю покритки.", "Поема", "9786175850749", "Катерина", 2017 },
                    { 4, 2, 4, "Драма-феєрія про Мавку й Лукаша.", "Драма", "9786176791119", "Лісова пісня", 2021 },
                    { 5, 2, 1, "Вибрані вірші, зокрема «Contra spem spero!».", "Поезія", "9789661411486", "Поезії", 2016 },
                    { 6, 2, 0, "Драма на сюжет легенди про Дон Жуана.", "Драма", "9786171211858", "Камінний господар", 2018 },
                    { 7, 3, 3, "Історична повість про оборону Тухольщини.", "Повість", "9789660312227", "Захар Беркут", 2020 },
                    { 8, 3, 2, "Соціально-психологічна драма з життя села.", "Драма", "9789661012591", "Украдене щастя", 2015 },
                    { 9, 3, 0, "Роман про адвоката Євгенія Рафаловича.", "Роман", "9786175852965", "Перехресні стежки", 2012 },
                    { 10, 4, 6, "Повість про кохання Івана й Марічки на тлі гуцульських звичаїв.", "Повість", "9786176793335", "Тіні забутих предків", 2022 },
                    { 11, 4, 2, "Імпресіоністична новела про відпочинок і повернення до себе.", "Новела", "9789661413701", "Intermezzo", 2019 },
                    { 12, 4, 1, "Повість про село і мрію про землю.", "Повість", "9786171214071", "Fata morgana", 2013 },
                    { 13, 5, 4, "Історичний роман у віршах про легендарну співачку.", "Роман у віршах", "9789660314443", "Маруся Чурай", 2020 },
                    { 14, 5, 3, "Роман-щоденник програміста на зламі тисячоліть.", "Роман", "9789661014816", "Записки українського самашедшого", 2011 },
                    { 15, 5, 0, "Історична поема про Богдана Хмельницького.", "Поема", "9786175855188", "Берестечко", 2010 },
                    { 16, 6, 2, "Роман про повернення до рідного міста на Сході.", "Роман", "9786176795551", "Ворошиловград", 2010 },
                    { 17, 6, 5, "Роман про три дні дороги через прифронтове місто.", "Роман", "9789661415927", "Інтернат", 2017 },
                    { 18, 6, 1, "Дев'ять історій і тридцять віршів про Харків.", "Новела", "9786171216297", "Месопотамія", 2014 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Authors_Name",
                table: "Authors",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Books_AuthorId",
                table: "Books",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_Books_Copies",
                table: "Books",
                column: "Copies");

            migrationBuilder.CreateIndex(
                name: "IX_Books_Isbn",
                table: "Books",
                column: "Isbn",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Books");

            migrationBuilder.DropTable(
                name: "Authors");
        }
    }
}

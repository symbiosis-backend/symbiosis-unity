namespace MahjongGame.Cosmic
{
    internal static class DLWCarbonResourcePresentation
    {
        internal static string Name(string id)
        {
            switch (id)
            {
                case "carbonaceous_rock": return "УГЛЕРОДИСТАЯ ПОРОДА";
                case "sulfide_ore": return "СУЛЬФИДНАЯ РУДА";
                case "phosphate_rock": return "ФОСФАТНАЯ ПОРОДА";
                case "carbon_concentrate": return "УГЛЕРОДНЫЙ КОНЦЕНТРАТ";
                case "sulfide_concentrate": return "СУЛЬФИДНЫЙ КОНЦЕНТРАТ";
                case "phosphate_concentrate": return "ФОСФАТНЫЙ КОНЦЕНТРАТ";
                default: return null;
            }
        }
        internal static bool IsRaw(string id) => id == "carbonaceous_rock" || id == "sulfide_ore" || id == "phosphate_rock";
        // Dedicated icons keep raw rock visually distinct from processed concentrate.
        internal static string IconPath(string id)
        {
            switch (id)
            {
                case "carbonaceous_rock": return "DynastyLegacy/dlw_icon_raw_carbonaceous_rock_v1";
                case "sulfide_ore": return "DynastyLegacy/dlw_icon_raw_sulfide_ore_v1";
                case "phosphate_rock": return "DynastyLegacy/dlw_icon_raw_phosphate_rock_v1";
                case "carbon_concentrate": return "DynastyLegacy/dlw_icon_carbon_concentrate_v1";
                case "sulfide_concentrate": return "DynastyLegacy/dlw_icon_sulfide_concentrate_v1";
                case "phosphate_concentrate": return "DynastyLegacy/dlw_icon_phosphate_concentrate_v1";
                default: return null;
            }
        }
        internal static string StationName(string id)
        {
            switch (id)
            {
                case "CarbonStation_01_Carbon": return "УГЛЕРОДНЫЙ РАЗРЕЗ";
                case "CarbonStation_02_Sulfide": return "СУЛЬФИДНЫЙ КАРЬЕР";
                case "CarbonStation_03_Phosphate": return "ФОСФАТНЫЙ КАРЬЕР";
                default: return "НАКОПИТЕЛЬ";
            }
        }
        internal static string StationDescription(string id)
        {
            if (id == "CarbonStation_04_Store")
                return "СТАНЦИЯ ОБСЛУЖИВАНИЯ «НАКОПИТЕЛЬ»\n\nПринимает и раздельно хранит общее сырьё трёх карьеров. Конвой доставляет партии в Центральный имперский переработчик сектора 11. Здесь не выпускаются концентраты. Личные станционные склады и трюм учитываются отдельно.";
            string material = id == "CarbonStation_01_Carbon" ? "Углеродистая порода содержит соединения углерода; это не чистый графит и не готовое топливо." :
                id == "CarbonStation_02_Sulfide" ? "Сульфидная руда содержит сульфидные минералы. Состав и выход металлов определяются анализом партии." :
                "Фосфатная порода содержит фосфатные минералы. Концентрат требует дальнейшей переработки, прежде чем станет удобрением.";
            return StationName(id) + "\n\n" + material + "\n\nДля работы нужен допуск «Добыча руды». Его выдаёт Марта Керн в Ковчеге Сплава, сектор 16. Здесь используется тот же навык.\n\nЗапустите цикл или повтор добычи. Сервер сохраняет сырьё в личном складе станции. Перенесите партию в трюм либо продайте прибывшему скупщику. Первичное обогащение выполняется в секторе 11.";
        }
    }
}

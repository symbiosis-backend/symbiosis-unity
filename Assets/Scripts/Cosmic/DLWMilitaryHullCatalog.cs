using System;
using System.Text;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    // Display specifications only; flight authority belongs to the server's ship definitions.
    internal static class DLWMilitaryHullCatalog
    {
        [Serializable] internal sealed class Skill
        {
            public string id, name;
            public int level;
        }

        [Serializable] internal sealed class Hull
        {
            public string id, name, role, special, description, crew, features;
            public int builtIn, small, medium, large, mediumWeapons, heavyWeapons, defenseMounts;
            public int minimumCrew, workingCrew, expeditionCrew, berths;
            public int power, basePower, shieldPower, weaponPower, utilityPower, reservePower;
            public Skill[] skills;
        }

        [Serializable] private sealed class Catalog { public string version; public Hull[] hulls; }
        private static Hull[] hulls;
        internal static Hull[] All
        {
            get
            {
                if (hulls != null) return hulls;
                TextAsset resource = global::DownloadedResources.Load<TextAsset>("DynastyLegacy/MilitaryShips/catalog");
                if (resource == null) throw new InvalidOperationException("Military ship catalog is missing.");
                var catalog = JsonUtility.FromJson<Catalog>(resource.text);
                if (catalog == null || catalog.hulls == null || catalog.hulls.Length != 5)
                    throw new InvalidOperationException("Military ship catalog must contain five hulls.");
                return hulls = catalog.hulls;
            }
        }

        internal static string Information(Hull h)
        {
            var s = new StringBuilder(2400);
            s.AppendLine(h.description).AppendLine();
            Heading(s, "ЭКИПАЖ");
            s.AppendLine($"Штатный вылет: <b>{h.minimumCrew}</b> персонажей");
            s.AppendLine($"{(h.id == "ark" ? "Работа мобильной базы" : "Полноценный бой")}: <b>{h.workingCrew}</b>");
            s.AppendLine($"Длительный рейс: <b>{h.expeditionCrew}</b>  •  Жилые места: <b>{h.berths}</b>");
            s.AppendLine(h.crew);
            s.AppendLine("Один персонаж занимает один активный пост. Несколько навыков могут принадлежать одному специалисту.").AppendLine();
            Heading(s, "ТРЕБОВАНИЯ К НАВЫКАМ · 0–100");
            foreach (Skill skill in h.skills) s.AppendLine($"{skill.name}: <b>{skill.level}</b>");
            s.AppendLine("Порог относится к специалисту на соответствующем посту. Оружейные системы требуются для боя; защитные — оператору защиты.").AppendLine();
            Heading(s, "ОТСЕКИ");
            s.AppendLine($"Встроенные: <b>{h.builtIn}</b>  •  Свободные: <b>{h.small + h.medium + h.large}</b>");
            s.AppendLine($"Малые: {h.small}  •  Средние: {h.medium}  •  Большие: {h.large}");
            s.AppendLine($"Всего внутренних помещений: <b>{h.builtIn + h.small + h.medium + h.large}</b>");
            if (h.id == "cruiser") s.AppendLine("Встроенные: мостик, инженерное ядро, жизнеобеспечение и жилой блок на 6 мест.");
            s.AppendLine("Встроенные помещения обязательны и улучшаются. Свободные отсеки заполняет игрок.");
            s.AppendLine("Малые: медпункт, сканеры, РЭБ, ремонтный пост, запас топлива.");
            s.AppendLine("Средние: трюм, мастерская, жилой блок, усиленный щит, малый дроновый ангар.");
            if (h.large > 0) s.AppendLine("Большие: полноценный ангар, госпиталь, производственный цех, энергомодуль или экспедиционный склад.");
            s.AppendLine();
            Heading(s, "ВНЕШНИЕ КРЕПЛЕНИЯ");
            s.AppendLine($"Средние оружейные: {h.mediumWeapons}  •  Тяжёлые оружейные: {h.heavyWeapons}");
            s.AppendLine($"Малые защитные: {h.defenseMounts}  •  Особые: {h.special}");
            s.AppendLine("Крепления отделены от внутренних отсеков. Заполнение всех мест не обязательно.").AppendLine();
            Heading(s, "ЭНЕРГИЯ · УСЛОВНЫЕ ЕДИНИЦЫ");
            s.AppendLine($"Реактор: <b>{h.power}</b>");
            s.AppendLine($"Основные системы: {h.basePower}  •  Щиты: {h.shieldPower}");
            s.AppendLine($"Вооружение: {h.weaponPower}  •  Сенсоры / специальные системы: {h.utilityPower}");
            s.AppendLine($"Свободный резерв: <b>{h.reservePower}</b>");
            s.AppendLine("Пример распределения мощности. Резерв доступен дополнительным модулям; при нехватке энергии требуется отключить потребители или улучшить реактор.").AppendLine();
            Heading(s, "ОСОБЕННОСТИ");
            s.AppendLine(h.features);
            s.AppendLine("Сборка ограничивается отсеками, креплениями, энергией и экипажем. Численные пределы массы, нагрева и расхода топлива ещё не определены.");
            return s.ToString();
        }

        private static void Heading(StringBuilder text, string title) =>
            text.Append("<color=#DBB361><b>").Append(title).AppendLine("</b></color>");
    }
}

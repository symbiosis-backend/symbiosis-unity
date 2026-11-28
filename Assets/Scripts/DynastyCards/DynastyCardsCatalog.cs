using System.Collections.Generic;

namespace MahjongGame.DynastyCards
{
    public static class DynastyCardsCatalog
    {
        public static List<DynastyCard> CreateDeck()
        {
            List<DynastyCard> deck = new List<DynastyCard>(80);
            int id = 1;
            Add(deck, ref id, 25, DynastyCardKind.Accusation, DynastyCardFamily.Action, "Обвинение!", "Цель в зоне влияния теряет 1 влияние, если не предъявит «Алиби».");
            Add(deck, ref id, 12, DynastyCardKind.Alibi, DynastyCardFamily.Action, "Алиби!", "Отменяет одно «Обвинение!».");
            Add(deck, ref id, 6, DynastyCardKind.Reconciliation, DynastyCardFamily.Action, "Примирение", "Восстановите 1 влияние.");
            Add(deck, ref id, 4, DynastyCardKind.Blackmail, DynastyCardFamily.Action, "Шантаж", "Заберите случайную карту у соседней цели.");
            Add(deck, ref id, 4, DynastyCardKind.Confiscation, DynastyCardFamily.Action, "Конфискация", "Сбросьте случайную карту выбранной цели.");
            Add(deck, ref id, 2, DynastyCardKind.Courier, DynastyCardFamily.Action, "Гонец", "Возьмите 2 карты.");
            Add(deck, ref id, 1, DynastyCardKind.Archive, DynastyCardFamily.Action, "Имперский архив", "Возьмите 3 карты.");
            Add(deck, ref id, 2, DynastyCardKind.Dossiers, DynastyCardFamily.Action, "Тайные досье", "Каждый живой игрок получает по карте.");
            Add(deck, ref id, 3, DynastyCardKind.Interrogation, DynastyCardFamily.Action, "Допрос", "Цель и вы по очереди сбрасываете «Обвинение!»; проигравший теряет влияние.");
            Add(deck, ref id, 2, DynastyCardKind.AntNestRiot, DynastyCardFamily.Action, "Бунт Муравейника", "Все соперники сбрасывают «Обвинение!» или теряют влияние.");
            Add(deck, ref id, 1, DynastyCardKind.PublicDenunciation, DynastyCardFamily.Action, "Публичное обличение", "Все соперники предъявляют «Алиби!» или теряют влияние.");
            Add(deck, ref id, 1, DynastyCardKind.CommonTable, DynastyCardFamily.Action, "Общий стол", "Все живые игроки восстанавливают 1 влияние.");
            Add(deck, ref id, 3, DynastyCardKind.FrozenWarrant, DynastyCardFamily.Permanent, "Ледяной ордер", "В начале хода цель может пропустить ход. Нельзя класть на Хранителя.");
            Add(deck, ref id, 1, DynastyCardKind.LastCountdown, DynastyCardFamily.Permanent, "Осколок Отсчёта", "Передаётся по кругу; при срыве наносит 3 урона.");
            Add(deck, ref id, 2, DynastyCardKind.Witness, DynastyCardFamily.Permanent, "Свидетель", "Даёт шанс автоматически отклонить «Обвинение!».");
            Add(deck, ref id, 2, DynastyCardKind.Veil, DynastyCardFamily.Permanent, "Зеркальная вуаль", "Другим сложнее достать вас: дистанция +1.");
            Add(deck, ref id, 1, DynastyCardKind.FarSight, DynastyCardFamily.Permanent, "Дальнее зрение", "Все цели считаются на 1 ближе.");
            Add(deck, ref id, 2, DynastyCardKind.WhisperWeb, DynastyCardFamily.Weapon, "Паутина шёпота", "Дальность 1; можно разыгрывать любое число обвинений.", 1);
            Add(deck, ref id, 3, DynastyCardKind.BronzeEdict, DynastyCardFamily.Weapon, "Бронзовый эдикт", "Дальность обвинения 2.", 2);
            Add(deck, ref id, 1, DynastyCardKind.JadeEdict, DynastyCardFamily.Weapon, "Нефритовый эдикт", "Дальность обвинения 3.", 3);
            Add(deck, ref id, 1, DynastyCardKind.RavenRoute, DynastyCardFamily.Weapon, "Вороний тракт", "Дальность обвинения 4.", 4);
            Add(deck, ref id, 1, DynastyCardKind.ImperialRoute, DynastyCardFamily.Weapon, "Имперский тракт", "Дальность обвинения 5.", 5);
            return deck;
        }

        public static List<DynastyCharacter> CreateCharacters()
        {
            return new List<DynastyCharacter>
            {
                C("Архивист Мэй", "Память Династии", "Когда теряет влияние, берёт карту.", 4, "draw_on_hit"),
                C("Ворон Каэл", "Слепой дознаватель", "Вторая карта добора иногда открывает ещё одну.", 4, "lucky_draw"),
                C("Тала Два Лика", "Голос Зеркала", "«Обвинение!» и «Алиби!» взаимозаменяемы.", 4, "swap_attack_defense"),
                C("Грин Безымянный", "Изгнанник границы", "Получив урон, крадёт карту у нападавшего.", 3, "steal_on_hit"),
                C("Илара Непреклонная", "Судья без сна", "В свой ход может обменять карту на восстановление влияния.", 4, "discard_heal"),
                C("Йордан Пепельный", "Свидетель бурь", "Имеет врождённую защиту Свидетеля.", 4, "natural_witness"),
                C("Кит Тихая Рука", "Сборщица слухов", "Вместо добора может взять случайную карту у соперника.", 4, "draw_from_player"),
                C("Лаки Рен", "Любимец Отсчёта", "Опасные проверки проходят для него чаще.", 4, "lucky_checks"),
                C("Пол Регрет", "Неприкасаемый", "Для других находится на дистанции +1.", 3, "far_target"),
                C("Педро Седой", "Хозяин отбросов", "Иногда возвращает верхнюю карту сброса.", 4, "recycle"),
                C("Роза Дулан", "Соколиный взор", "Все цели для неё на дистанции -1.", 4, "near_targets"),
                C("Сид Кестрел", "Полевой лекарь", "Может сбросить 2 карты и восстановить влияние.", 4, "two_discard_heal"),
                C("Слаб Клык", "Неотвратимый", "От его обвинения нужны два Алиби.", 4, "double_defense"),
                C("Сьюзи Лафай", "Пустая ладонь", "Оставшись без карт, берёт карту.", 4, "empty_draw"),
                C("Стервятник Сэм", "Наследник изгнанных", "Получает карты выбывшего игрока.", 4, "loot_exile"),
                C("Вилли Кид", "Неумолкающий глашатай", "Может разыгрывать обвинения без ограничения.", 4, "unlimited_attack")
            };
        }

        private static DynastyCharacter C(string name, string epithet, string ability, int max, string key)
        {
            return new DynastyCharacter { Name = name, Epithet = epithet, Ability = ability, MaxInfluence = max, AbilityKey = key };
        }

        private static void Add(List<DynastyCard> deck, ref int id, int count, DynastyCardKind kind, DynastyCardFamily family, string name, string text, int range = 0)
        {
            DynastyCard template = new DynastyCard { Kind = kind, Family = family, Name = name, ShortText = text, Range = range };
            for (int i = 0; i < count; i++)
                deck.Add(template.Clone(id++));
        }
    }
}

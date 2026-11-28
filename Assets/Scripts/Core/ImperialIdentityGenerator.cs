using System;
using UnityEngine;

namespace MahjongGame
{
    public enum ImperialIdentityAffinity
    {
        Inquiry = 0,
        Survival = 1,
        Empathy = 2,
        Resolve = 3
    }

    [Serializable]
    public sealed class ImperialGeneratedIdentity
    {
        public string GivenName;
        public string FamilyName;
        public int Age;
        public PlayerGender Gender;
        public string PortraitId;
        public string BackgroundId;
        public string FrameId;
        public string Role;
        public string Biography;

        public string FullName => (GivenName + " " + FamilyName).Trim();
    }

    public static class ImperialIdentityGenerator
    {
        private readonly struct RoleEntry
        {
            public readonly string Male;
            public readonly string Female;
            public readonly ImperialIdentityAffinity Affinity;

            public RoleEntry(string male, string female, ImperialIdentityAffinity affinity)
            {
                Male = male;
                Female = female;
                Affinity = affinity;
            }

            public string ForGender(PlayerGender gender)
            {
                return gender == PlayerGender.Female ? Female : Male;
            }
        }

        private static readonly string[] MaleNames =
        {
            "Алекс", "Арден", "Артём", "Борис", "Валентин", "Виктор", "Гектор", "Дамир",
            "Даниэль", "Денис", "Елисей", "Ивар", "Илья", "Кай", "Кирилл", "Леон",
            "Лука", "Максим", "Марк", "Мирон", "Никита", "Олег", "Орест", "Ринат",
            "Роман", "Северин", "Семён", "Теодор", "Тимур", "Феликс", "Эдгар", "Эмиль",
            "Эрик", "Юлиан", "Ян", "Яромир", "Аврелий", "Кассиан", "Назар", "Ратмир",
            "Адриан", "Алан", "Альберт", "Амир", "Андрей", "Антон", "Арман", "Арсений",
            "Аскар", "Богдан", "Вадим", "Валерий", "Вильгельм", "Влад", "Владислав", "Габриэль",
            "Гаррет", "Генрих", "Георгий", "Герман", "Глеб", "Давид", "Дариус", "Демьян",
            "Джалиль", "Доминик", "Егор", "Закир", "Зейн", "Идрис", "Исаак", "Конрад",
            "Кристиан", "Лев", "Лоренц", "Марсель", "Матвей", "Михаил", "Натан", "Нильс",
            "Оливер", "Омар", "Павел", "Рафаэль", "Реми", "Роберт", "Родион", "Руслан",
            "Самир", "Станислав", "Тарек", "Томас", "Ульрих", "Фарид", "Филипп", "Халид",
            "Харун", "Чарльз", "Шамиль", "Эдвард", "Элиас", "Энвер", "Юсуф", "Яков",
            "Арон", "Бастиан", "Бренн", "Вигго", "Даррен", "Кенан", "Лиам", "Матео",
            "Ноэль", "Рагнар", "Саймон", "Тристан", "Финн", "Хьюго", "Эван", "Элиан"
        };

        private static readonly string[] FemaleNames =
        {
            "Ада", "Аделина", "Алиса", "Амира", "Анна", "Астра", "Валерия", "Веста",
            "Виктория", "Грета", "Дарья", "Диана", "Ева", "Елена", "Зара", "Инесса",
            "Ирина", "Кира", "Лада", "Лея", "Лиана", "Лидия", "Майя", "Мира",
            "Надия", "Ника", "Оливия", "Рада", "Рената", "Селена", "София", "Таисия",
            "Тея", "Элина", "Эмма", "Юна", "Яна", "Аврора", "Кассия", "Нора",
            "Агата", "Айла", "Алёна", "Амалия", "Амина", "Анастасия", "Ариана", "Ариэль",
            "Белла", "Вера", "Виола", "Габриэла", "Гая", "Далия", "Дейра", "Джана",
            "Екатерина", "Жасмин", "Злата", "Ида", "Изабель", "Инга", "Камилла", "Карина",
            "Клара", "Лана", "Лейла", "Лора", "Луиза", "Маргарита", "Марина", "Мелисса",
            "Милана", "Наоми", "Наталья", "Оксана", "Паула", "Полина", "Рания", "Рейна",
            "Рита", "Роза", "Сабина", "Сара", "Светлана", "Серафина", "Сильвия", "Тамара",
            "Тереза", "Ульяна", "Фарида", "Фрейя", "Хана", "Хельга", "Ширин", "Эвелина",
            "Элиза", "Эрика", "Юлия", "Ясмин", "Аурелия", "Беатрис", "Вивьен", "Даная",
            "Илария", "Калиста", "Ливия", "Марселина", "Нерин", "Офелия", "Равена", "Сая",
            "Талия", "Фиона", "Целеста", "Эйра", "Эстель", "Юмира", "Ария", "Нэя"
        };

        private static readonly string[] FamilyNames =
        {
            "Аверин", "Аксель", "Алмазов", "Андрейн", "Арден", "Белозёр", "Берестов", "Вейр",
            "Ветров", "Воронцов", "Галеев", "Грант", "Державин", "Дорн", "Елагин", "Жаров",
            "Зорин", "Искров", "Калинин", "Каменев", "Кассар", "Ковалев", "Корвин", "Крылов",
            "Лазарев", "Ланской", "Лебедев", "Марен", "Мельников", "Мирский", "Неверов", "Норд",
            "Орлов", "Палладин", "Ратников", "Рейнер", "Романов", "Савин", "Северский", "Серов",
            "Соколов", "Солар", "Стрельцов", "Талер", "Туманов", "Фарен", "Федоров", "Холодов",
            "Чернов", "Шторм", "Элер", "Юрьев", "Яров", "Астэр", "Вальд", "Крейн",
            "Морозов", "Рунов", "Тернов", "Эйден", "Коваль", "Лисов", "Озерский", "Рассветов",
            "Аббас", "Абрамов", "Адалир", "Азаров", "Айдин", "Аквилон", "Алексеев", "Альварес",
            "Амари", "Амиров", "Андерс", "Андерсен", "Анкар", "Аркадин", "Армстронг", "Аслан",
            "Астахов", "Аурен", "Багров", "Байрон", "Беккер", "Беллин", "Блейк", "Брандт",
            "Браун", "Бруно", "Валлен", "Варга", "Васильев", "Вега", "Вельт", "Вернер",
            "Вилар", "Винтер", "Волков", "Восс", "Габри", "Гарсиа", "Геллер", "Грей",
            "Громов", "Давен", "Даль", "Демир", "Дрейк", "Дюран", "Ермаков", "Жданов",
            "Зайцев", "Зейн", "Иванов", "Идрис", "Кайзер", "Карим", "Кассини", "Келлер",
            "Ким", "Клайн", "Козлов", "Коллинз", "Коновалов", "Королев", "Коста", "Крамер",
            "Ларсен", "Левин", "Лин", "Локк", "Лорен", "Макаров", "Малик", "Марков",
            "Мартен", "Моралес", "Морган", "Мурад", "Найт", "Нильсен", "Новак", "Окада",
            "Ортега", "Осман", "Пак", "Петров", "Рамирес", "Рахман", "Ривера", "Рихтер",
            "Роуэн", "Рубин", "Саид", "Сандер", "Сато", "Сафин", "Сильва", "Синклер",
            "Смирнов", "Сорен", "Стефан", "Танака", "Тейт", "Тесла", "Тодоров", "Торн",
            "Хан", "Харпер", "Хасан", "Хейл", "Хольм", "Цай", "Чен", "Шварц",
            "Шмидт", "Шульц", "Юн", "Ямамото", "Астэрон", "Вольт", "Гелиос", "Дрейвен",
            "Кварц", "Лумен", "Нокс", "Орион", "Прайм", "Реликт", "Сигма", "Тирен",
            "Фрост", "Эхо", "Эридан", "Варден", "Каэль", "Меридиан", "Скай", "Аурис",
            "Валк", "Декстер", "Икар", "Корт", "Мерсер", "Рейес", "Солано", "Тарнов",
            "Энгель", "Юнг", "Абель", "Борн", "Вален", "Грин", "Дакар", "Зетта",
            "Кросс", "Лайт", "Монро", "Норден", "Рейн", "Стерн", "Форд", "Эверест"
        };

        private static readonly string[] ColonialSurnameRoots =
        {
            "Авел", "Акс", "Альтер", "Арден", "Арк", "Астер", "Аур", "Бейл",
            "Вален", "Варн", "Вейл", "Вель", "Верден", "Вир", "Гален", "Гард",
            "Гели", "Гран", "Дален", "Дар", "Дель", "Дор", "Зайр", "Зен",
            "Ивен", "Илар", "Каэл", "Калдер", "Кар", "Касс", "Кел", "Корвен",
            "Лан", "Лар", "Лей", "Лор", "Марен", "Мер", "Мирен", "Навар",
            "Нейр", "Нор", "Орден", "Орин", "Равен", "Рай", "Рей", "Рен",
            "Риан", "Савер", "Сайр", "Селен", "Сол", "Тален", "Тар", "Тир",
            "Торен", "Фар", "Фер", "Хель", "Эйд", "Элар", "Эрен", "Юн",
            "Яр", "Зор", "Квей", "Люмен", "Некс", "Ори", "Прай", "Сиг",
            "Тер", "Валк", "Крио", "Нов", "Экс", "Ворт", "Лир", "Маль"
        };

        private static readonly string[] ColonialSurnameEndings =
        {
            "ан", "ар", "ен", "ер", "ин", "ир", "ис", "он", "ор", "ос",
            "аль", "анс", "ант", "ари", "аро", "ель", "енко", "ес", "ет", "иан",
            "иус", "ов", "рей", "рин", "сен", "тар", "тель", "тир", "тор", "вальд",
            "вейн", "гард", "лор", "мир", "нель", "скай", "зор", "дель", "кросс", "мар"
        };

        private static readonly RoleEntry[] Roles =
        {
            new RoleEntry("Лаборант", "Лаборантка", ImperialIdentityAffinity.Inquiry),
            new RoleEntry("Геномный архивист", "Геномная архивистка", ImperialIdentityAffinity.Inquiry),
            new RoleEntry("Инженер систем", "Инженер систем", ImperialIdentityAffinity.Inquiry),
            new RoleEntry("Ксенобиолог", "Ксенобиолог", ImperialIdentityAffinity.Inquiry),
            new RoleEntry("Картограф разломов", "Картограф разломов", ImperialIdentityAffinity.Inquiry),
            new RoleEntry("Техник реактора", "Техник реактора", ImperialIdentityAffinity.Inquiry),
            new RoleEntry("Аналитик сигналов", "Аналитик сигналов", ImperialIdentityAffinity.Inquiry),
            new RoleEntry("Исследователь Коррозии", "Исследовательница Коррозии", ImperialIdentityAffinity.Inquiry),
            new RoleEntry("Пилот грузового челнока", "Пилот грузового челнока", ImperialIdentityAffinity.Survival),
            new RoleEntry("Разведчик окраин", "Разведчица окраин", ImperialIdentityAffinity.Survival),
            new RoleEntry("Шахтёр астероидов", "Шахтёр астероидов", ImperialIdentityAffinity.Survival),
            new RoleEntry("Механик дальнего рейса", "Механик дальнего рейса", ImperialIdentityAffinity.Survival),
            new RoleEntry("Сборщик реликтов", "Сборщица реликтов", ImperialIdentityAffinity.Survival),
            new RoleEntry("Навигатор", "Навигатор", ImperialIdentityAffinity.Survival),
            new RoleEntry("Оператор криосклада", "Оператор криосклада", ImperialIdentityAffinity.Survival),
            new RoleEntry("Колониальный агроном", "Колониальная агрономка", ImperialIdentityAffinity.Survival),
            new RoleEntry("Полевой медик", "Полевая медик", ImperialIdentityAffinity.Empathy),
            new RoleEntry("Куратор переселенцев", "Куратор переселенцев", ImperialIdentityAffinity.Empathy),
            new RoleEntry("Дипломатический связной", "Дипломатическая связная", ImperialIdentityAffinity.Empathy),
            new RoleEntry("Наставник кадетов", "Наставница кадетов", ImperialIdentityAffinity.Empathy),
            new RoleEntry("Психолог экипажа", "Психолог экипажа", ImperialIdentityAffinity.Empathy),
            new RoleEntry("Смотритель жилого сектора", "Смотрительница жилого сектора", ImperialIdentityAffinity.Empathy),
            new RoleEntry("Посредник караванов", "Посредница караванов", ImperialIdentityAffinity.Empathy),
            new RoleEntry("Хранитель памяти", "Хранительница памяти", ImperialIdentityAffinity.Empathy),
            new RoleEntry("Офицер охраны", "Офицер охраны", ImperialIdentityAffinity.Resolve),
            new RoleEntry("Капитан патруля", "Капитан патруля", ImperialIdentityAffinity.Resolve),
            new RoleEntry("Тактический координатор", "Тактическая координаторка", ImperialIdentityAffinity.Resolve),
            new RoleEntry("Спасатель", "Спасательница", ImperialIdentityAffinity.Resolve),
            new RoleEntry("Инструктор ополчения", "Инструктор ополчения", ImperialIdentityAffinity.Resolve),
            new RoleEntry("Оператор боевого дрона", "Оператор боевого дрона", ImperialIdentityAffinity.Resolve),
            new RoleEntry("Телохранитель", "Телохранительница", ImperialIdentityAffinity.Resolve),
            new RoleEntry("Командир экспедиции", "Командир экспедиции", ImperialIdentityAffinity.Resolve)
        };

        private static readonly string[] Origins =
        {
            "Детство прошло на тесной орбитальной верфи, где каждый исправный фильтр ценился выше обещаний.",
            "Первые годы жизни связаны с сельскохозяйственным куполом на холодной колонии.",
            "В архиве сохранились следы воспитания на торговом караване между удалёнными системами.",
            "Ранние записи указывают на шахтёрское поселение в поясе нестабильных астероидов.",
            "Происхождение связано с перенаселённым нижним уровнем старой колонии.",
            "Детские годы прошли среди исследовательских модулей на границе изученного пространства.",
            "Архив относит происхождение к семье техников межзвёздного флота.",
            "Первые воспоминания ведут к госпитальному кораблю, принимавшему беженцев.",
            "Следы биографии начинаются в учебном секторе независимой станции.",
            "Ранний период жизни прошёл в кочующем ремонтном доке.",
            "Архивные фрагменты связывают детство с закрытым научным анклавом.",
            "Происхождение отмечено как колониальное, но название родного мира утрачено.",
            "Первые годы прошли в семье навигаторов, не задерживавшейся в одной системе.",
            "Записи указывают на приют при аварийно-спасательной службе.",
            "Детство связано с мирной станцией, позднее исчезнувшей с карт связи.",
            "Ранние данные происходят из поселения, пережившего первую волну Коррозии."
        };

        private static readonly string[] TurningPoints =
        {
            "После аварии транспортного узла пришлось самостоятельно выводить людей из обесточенного сектора.",
            "Во время эвакуации колонии была потеряна большая часть личного архива.",
            "Однажды удалось расшифровать сигнал с корабля, считавшегося погибшим много лет назад.",
            "Контракт дальней экспедиции закончился исчезновением остальных членов экипажа.",
            "Служба на карантинной линии оставила множество вопросов без официальных ответов.",
            "После встречи с зоной Коррозии медицинские записи были частично засекречены.",
            "Участие в спасательной операции принесло уважение экипажа и внимание неизвестных наблюдателей.",
            "Конфликт с руководством закончился переводом на окраину без права обжалования.",
            "Найденный в обломках навигационный модуль содержал координаты неизвестного сектора.",
            "Последний рейс начался как обычная перевозка, но завершился экстренным криосном.",
            "Свидетельство о диверсии исчезло из реестра за несколько часов до допроса.",
            "Попытка защитить колонистов привела к нарушению прямого приказа.",
            "Долг перед погибшим товарищем остался единственной устойчивой частью памяти.",
            "Неизвестный покровитель оплатил место в криокапсуле, не оставив имени.",
            "Перед погружением в сон была получена посылка, содержание которой отсутствует в капсуле.",
            "Последняя смена завершилась тревогой, после которой архив обрывается."
        };

        private static readonly string[] PresentHooks =
        {
            "Теперь прошлое придётся восстанавливать по чужим реестрам и собственным реакциям.",
            "Причина появления у внешнего пояса Империи остаётся неизвестной.",
            "В памяти сохранилось ощущение незавершённого задания.",
            "Кто-то намеренно удалил часть идентификационных данных.",
            "ЛЮМЕН обнаруживает в записях следы постороннего редактирования.",
            "Имперские архивы могут дать ответы, если позволят получить к ним доступ.",
            "Среди уцелевших данных повторяется координата, которой нет на официальных картах.",
            "Криокапсула несёт серийный номер давно закрытой программы.",
            "Неизвестная сторона продолжает искать сигнал этой капсулы.",
            "Пробуждение может оказаться частью чьего-то давно подготовленного плана.",
            "От прошлого осталось только имя и профессиональные рефлексы.",
            "Первой целью становится получение законного места среди выживших."
        };

        private static readonly string[] PersonalTraits =
        {
            "быстро запоминает маршруты и расположение механизмов",
            "сохраняет ясность мышления при аварийной тревоге",
            "легко распознаёт ложь по голосу собеседника",
            "проявляет необычное терпение к сложным исследованиям",
            "умеет собирать команду из незнакомых людей",
            "почти безошибочно чувствует изменение гравитации",
            "выдерживает длительную работу в полной изоляции",
            "обладает редкой зрительной памятью",
            "инстинктивно оценивает безопасные пути отхода",
            "легко осваивает незнакомые технические системы",
            "сохраняет спокойствие рядом с повреждёнными реакторами",
            "замечает мелкие несоответствия в официальных отчётах",
            "хорошо ориентируется по звёздным картам старого образца",
            "умеет договариваться с враждующими экипажами",
            "не теряет работоспособность при длительном недосыпании",
            "обладает точными руками и устойчивым вниманием",
            "быстро устанавливает доверие с напуганными людьми",
            "слышит неисправности механизмов раньше диагностических систем",
            "умеет скрывать эмоции во время переговоров",
            "проявляет выраженную устойчивость к криогенной дезориентации",
            "предпочитает проверять факты самостоятельно",
            "запоминает лица даже после единственной встречи",
            "умеет принимать решения при неполных данных",
            "защищает слабых, даже нарушая инструкции",
            "обладает сильным пространственным воображением",
            "быстро восстанавливается после физических нагрузок",
            "умеет находить применение бесполезным на вид деталям",
            "чувствует настроение группы до появления открытого конфликта",
            "показывает необычную дисциплину в опасной обстановке",
            "сохраняет тайну даже под серьёзным давлением",
            "обладает талантом к импровизированному ремонту",
            "редко забывает однажды данное обещание"
        };

        private static readonly string[] PersonalBurdens =
        {
            "но избегает разговоров о родном мире",
            "но плохо переносит полностью замкнутые отсеки",
            "но не доверяет автоматическим медицинским системам",
            "но испытывает тревогу при звуке аварийных сирен",
            "но отказывается оставлять людей во время эвакуации",
            "но скрывает происхождение старого шрама",
            "но не помнит, откуда знает закрытые военные коды",
            "но болезненно реагирует на упоминание Коррозии",
            "но периодически слышит несуществующий радиосигнал",
            "но не способен вспомнить лица своей семьи",
            "но испытывает необъяснимую неприязнь к имперским архивам",
            "но хранит координаты системы, которой нет на картах",
            "но не может объяснить наличие чужого жетона среди вещей",
            "но берёт на себя больше ответственности, чем возможно вынести",
            "но никогда не снимает повреждённый браслет идентификации",
            "но боится снова погружаться в криосон",
            "но не верит официальной причине гибели прежнего экипажа",
            "но избегает прямых вопросов о последнем контракте",
            "но иногда отвечает на имя, отсутствующее в реестре",
            "но считает один фрагмент памяти искусственно созданным",
            "но не умеет отступать после принятого решения",
            "но скрывает сильную зависимость от мнения команды",
            "но испытывает провалы памяти рядом с варп-установками",
            "но отказывается пользоваться оружием неизвестного происхождения",
            "но опасается людей в форме карантинной службы",
            "но просыпается от повторяющегося сна о покинутой станции",
            "но не может пройти мимо работающего сигнала бедствия",
            "но воспринимает любое обещание как формальный контракт",
            "но слишком легко рискует ради новых сведений",
            "но подозревает, что часть биографии принадлежит другому человеку",
            "но скрывает повреждение нейроинтерфейса",
            "но считает, что за капсулой продолжают следить"
        };

        public static ImperialGeneratedIdentity Generate(
            PlayerGender gender,
            int inquiry,
            int survival,
            int empathy,
            int resolve)
        {
            PlayerGender safeGender = gender == PlayerGender.Female ? PlayerGender.Female : PlayerGender.Male;
            string[] names = safeGender == PlayerGender.Female ? FemaleNames : MaleNames;
            RoleEntry role = PickRole(GetDominantAffinity(inquiry, survival, empathy, resolve));
            string portraitId = PickPortraitId(safeGender);

            return new ImperialGeneratedIdentity
            {
                GivenName = GenerateGivenName(names),
                FamilyName = AdaptFamilyName(GenerateFamilyName(), safeGender),
                Age = UnityEngine.Random.Range(18, 64),
                Gender = safeGender,
                PortraitId = portraitId,
                BackgroundId = Pick(ProfileAvatarBuilderCatalog.BackgroundIds),
                FrameId = "industrial",
                Role = role.ForGender(safeGender),
                Biography = BuildBiography()
            };
        }

        private static RoleEntry PickRole(ImperialIdentityAffinity affinity)
        {
            if (UnityEngine.Random.value < 0.65f)
            {
                int matchingCount = 0;
                for (int i = 0; i < Roles.Length; i++)
                {
                    if (Roles[i].Affinity == affinity)
                        matchingCount++;
                }

                int selected = UnityEngine.Random.Range(0, matchingCount);
                for (int i = 0; i < Roles.Length; i++)
                {
                    if (Roles[i].Affinity != affinity)
                        continue;

                    if (selected-- == 0)
                        return Roles[i];
                }
            }

            return Roles[UnityEngine.Random.Range(0, Roles.Length)];
        }

        private static ImperialIdentityAffinity GetDominantAffinity(int inquiry, int survival, int empathy, int resolve)
        {
            int highest = Mathf.Max(inquiry, survival, empathy, resolve);
            ImperialIdentityAffinity[] candidates = new ImperialIdentityAffinity[4];
            int count = 0;
            if (inquiry == highest) candidates[count++] = ImperialIdentityAffinity.Inquiry;
            if (survival == highest) candidates[count++] = ImperialIdentityAffinity.Survival;
            if (empathy == highest) candidates[count++] = ImperialIdentityAffinity.Empathy;
            if (resolve == highest) candidates[count++] = ImperialIdentityAffinity.Resolve;
            return candidates[UnityEngine.Random.Range(0, Mathf.Max(1, count))];
        }

        private static string Pick(string[] values)
        {
            return values[UnityEngine.Random.Range(0, values.Length)];
        }

        internal static string RollGivenName(PlayerGender gender) =>
            GenerateGivenName(gender == PlayerGender.Female ? FemaleNames : MaleNames);

        internal static string RollFamilyName(PlayerGender gender) =>
            AdaptFamilyName(GenerateFamilyName(), gender);

        private static string GenerateGivenName(string[] names)
        {
            string first = Pick(names);
            if (UnityEngine.Random.value >= 0.14f)
                return first;

            string second = Pick(names);
            int guard = 0;
            while (second == first && guard++ < 6)
                second = Pick(names);
            return second == first ? first : first + "-" + second;
        }

        private static string PickPortraitId(PlayerGender gender)
        {
            string prefix = gender == PlayerGender.Female ? "female_" : "male_";
            string[] ids = ProfileAvatarBuilderCatalog.PortraitIds;
            int count = 0;
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i].StartsWith(prefix, StringComparison.Ordinal))
                    count++;
            }

            int selected = UnityEngine.Random.Range(0, Mathf.Max(1, count));
            for (int i = 0; i < ids.Length; i++)
            {
                if (!ids[i].StartsWith(prefix, StringComparison.Ordinal))
                    continue;

                if (selected-- == 0)
                    return ids[i];
            }

            return gender == PlayerGender.Female ? "female_01" : "male_01";
        }

        private static string GenerateFamilyName()
        {
            if (UnityEngine.Random.value < 0.48f)
                return Pick(FamilyNames);

            return Pick(ColonialSurnameRoots) + Pick(ColonialSurnameEndings);
        }

        private static readonly string[][,] LocalizedBiographyParts =
        {
            new string[,]
            {
                { "Ранние записи указывают на шахтёрское поселение в поясе нестабильных астероидов.", "Early records point to a mining settlement in an unstable asteroid belt.", "İlk kayıtlar, kararsız bir asteroit kuşağındaki maden yerleşimini işaret ediyor.", "Frühe Aufzeichnungen weisen auf eine Bergbausiedlung in einem instabilen Asteroidengürtel hin." },
                { "Первые годы жизни прошли на госпитальном корабле, принимавшем беженцев.", "The first years of life were spent aboard a hospital ship that took in refugees.", "Yaşamının ilk yılları, mültecileri kabul eden bir hastane gemisinde geçti.", "Die ersten Lebensjahre vergingen auf einem Lazarettschiff, das Geflüchtete aufnahm." },
                { "Детство прошло на орбитальной верфи.", "Childhood was spent at an orbital shipyard.", "Çocukluğu bir yörünge tersanesinde geçti.", "Die Kindheit verging auf einer Orbitalwerft." },
                { "Семья навигаторов редко задерживалась в одной системе.", "The family of navigators rarely stayed in one system for long.", "Seyrüsefer uzmanlarından oluşan ailesi hiçbir sistemde uzun süre kalmazdı.", "Die Navigatorenfamilie blieb selten lange in einem System." },
            },
            new string[,]
            {
                { "Во время эвакуации колонии был потерян личный архив.", "The personal archive was lost during the colony evacuation.", "Koloninin tahliyesi sırasında kişisel arşivi kayboldu.", "Bei der Evakuierung der Kolonie ging das persönliche Archiv verloren." },
                { "В обломках обнаружился модуль с координатами неизвестного сектора.", "A module containing the coordinates of an unknown sector was found in the wreckage.", "Enkazda bilinmeyen bir sektörün koordinatlarını içeren bir modül bulundu.", "Im Wrack wurde ein Modul mit den Koordinaten eines unbekannten Sektors gefunden." },
                { "Последний рейс закончился экстренным криосном.", "The last voyage ended in emergency cryosleep.", "Son sefer acil kriyo uykusuyla sona erdi.", "Die letzte Reise endete in einem Not-Kryoschlaf." },
                { "Дальняя экспедиция закончилась исчезновением экипажа.", "The deep-space expedition ended with the disappearance of the crew.", "Uzak uzay seferi, mürettebatın kaybolmasıyla sonuçlandı.", "Die Fernexpedition endete mit dem Verschwinden der Besatzung." },
            },
            new string[,]
            {
                { "В аварийных ситуациях сохраняет спокойствие, но избегает замкнутых отсеков.", "Stays calm in emergencies but avoids confined compartments.", "Acil durumlarda sakin kalır ama kapalı bölmelerden kaçınır.", "Bleibt in Notfällen ruhig, meidet aber enge Abteile." },
                { "Быстро запоминает маршруты, но не доверяет автоматическим медицинским системам.", "Memorizes routes quickly but distrusts automated medical systems.", "Güzergâhları hızla ezberler ama otomatik tıbbi sistemlere güvenmez.", "Merkt sich Routen schnell, misstraut aber automatisierten medizinischen Systemen." },
                { "Умеет договариваться с враждующими экипажами, но берёт на себя слишком много ответственности.", "Can negotiate with rival crews but takes on too much responsibility.", "Birbiriyle çatışan mürettebatlarla uzlaşabilir ama gereğinden fazla sorumluluk üstlenir.", "Kann mit verfeindeten Besatzungen verhandeln, übernimmt aber zu viel Verantwortung." },
                { "Талант к импровизированному ремонту сочетается с необъяснимой неприязнью к имперским архивам.", "A talent for improvised repairs comes with an unexplained aversion to Imperial archives.", "Doğaçlama onarım becerisine, İmparatorluk arşivlerine karşı açıklanamayan bir isteksizlik eşlik eder.", "Ein Talent für improvisierte Reparaturen geht mit einer unerklärlichen Abneigung gegen die imperialen Archive einher." },
            },
            new string[,]
            {
                { "ЛЮМЕН находит в записях следы постороннего редактирования.", "LUMEN finds signs that someone altered the records.", "LÜMEN, kayıtlarda dışarıdan müdahale izleri bulur.", "LUMEN findet Hinweise darauf, dass jemand die Aufzeichnungen verändert hat." },
                { "Криокапсула несёт серийный номер давно закрытой программы.", "The cryopod bears the serial number of a long-discontinued program.", "Kriyo kapsülü, yıllar önce kapatılan bir programın seri numarasını taşıyor.", "Die Kryokapsel trägt die Seriennummer eines längst eingestellten Programms." },
                { "В памяти осталось ощущение незавершённого задания.", "A sense of unfinished duty lingers in memory.", "Belleğinde yarım kalmış bir görev hissi var.", "In der Erinnerung bleibt das Gefühl eines unerledigten Auftrags." },
                { "Первой целью становится поиск законного места среди выживших.", "The first priority is to find a lawful place among the survivors.", "İlk hedefi, hayatta kalanlar arasında yasal bir yer edinmek.", "Das erste Ziel ist ein rechtmäßiger Platz unter den Überlebenden." },
            },
        };

        internal static string BuildLocalizedBiography(GameLanguage language)
        {
            int column = language switch
            {
                GameLanguage.English => 1,
                GameLanguage.Turkish => 2,
                GameLanguage.German => 3,
                _ => 0
            };
            var sentences = new string[LocalizedBiographyParts.Length];
            for (int i = 0; i < sentences.Length; i++)
            {
                string[,] options = LocalizedBiographyParts[i];
                sentences[i] = options[UnityEngine.Random.Range(0, options.GetLength(0)), column];
            }
            return string.Join(" ", sentences);
        }

        private static string BuildBiography()
        {
            return Pick(Origins)
                + " " + Pick(TurningPoints)
                + " Реестровая пометка: " + Pick(PersonalTraits) + ", " + Pick(PersonalBurdens) + ". "
                + Pick(PresentHooks);
        }

        private static string AdaptFamilyName(string familyName, PlayerGender gender)
        {
            if (gender != PlayerGender.Female || string.IsNullOrWhiteSpace(familyName))
                return familyName;

            if (familyName.EndsWith("ский", StringComparison.Ordinal))
                return familyName.Substring(0, familyName.Length - 4) + "ская";

            if (familyName.EndsWith("цкий", StringComparison.Ordinal))
                return familyName.Substring(0, familyName.Length - 4) + "цкая";

            if (familyName.EndsWith("ов", StringComparison.Ordinal)
                || familyName.EndsWith("ев", StringComparison.Ordinal)
                || familyName.EndsWith("ёв", StringComparison.Ordinal)
                || familyName.EndsWith("ин", StringComparison.Ordinal)
                || familyName.EndsWith("ын", StringComparison.Ordinal))
            {
                return familyName + "а";
            }

            return familyName;
        }
    }
}

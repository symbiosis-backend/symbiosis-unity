namespace MahjongGame.Cosmic
{
    // Presentation of existing gate decisions only. Never used to decide access.
    internal static class DLWTransitGateText
    {
        private static string L(string ru,string en,string tr,string de) =>
            (AppSettings.I!=null?AppSettings.I.Language:GameLanguage.Russian) switch
            {GameLanguage.English=>en,GameLanguage.Turkish=>tr,GameLanguage.German=>de,_=>ru};

        internal static string Localize(string value) => value switch
        {
            "ДОСТУП ЗАПРЕЩЁН · ОРАНЖЕВЫЙ ПОЯС"=>L(value,"ACCESS DENIED · ORANGE BELT","ERİŞİM REDDEDİLDİ · TURUNCU KUŞAK","ZUGANG VERWEIGERT · ORANGER GÜRTEL"),
            "Статус резидента действует только в публичных секторах. Нужен более высокий имперский статус."=>L(value,"Resident status applies only to public sectors. A higher imperial status is required.","Yerleşik statüsü yalnızca halka açık sektörlerde geçerlidir. Daha yüksek bir imparatorluk statüsü gerekir.","Der Einwohnerstatus gilt nur in öffentlichen Sektoren. Ein höherer imperialer Status ist erforderlich."),
            "ВЫХОД РАЗРЕШЁН"=>L(value,"EXIT PERMITTED","ÇIKIŞA İZİN VERİLDİ","AUSREISE GESTATTET"),
            "Маршрут ведёт к внешнему поясу. Кольцо готово к переходу."=>L(value,"The route leads to the outer belt. The ring is ready for transit.","Rota dış kuşağa gider. Halka geçişe hazır.","Die Route führt zum äußeren Gürtel. Der Ring ist für den Übergang bereit."),
            "ДОСТУП ЗАПРЕЩЁН · ВРАЖДЕБНЫЙ ОБЪЕКТ"=>L(value,"ACCESS DENIED · HOSTILE OBJECT","ERİŞİM REDDEDİLDİ · DÜŞMAN NESNE","ZUGANG VERWEIGERT · FEINDLICHES OBJEKT"),
            "Коридор заблокирован. Охрана перешла в режим предупреждения."=>L(value,"The corridor is blocked. Security has entered warning mode.","Koridor kapalı. Güvenlik uyarı durumuna geçti.","Der Korridor ist gesperrt. Die Wachen sind in Warnbereitschaft."),
            "ДОСТУП ЗАПРЕЩЁН · РОЗЫСК"=>L(value,"ACCESS DENIED · WANTED","ERİŞİM REDDEDİLDİ · ARANIYOR","ZUGANG VERWEIGERT · GESUCHT"),
            "Охрана требует остановиться для проверки. Автоматический огонь не открыт."=>L(value,"Security requires you to stop for inspection. Automatic fire has not been opened.","Güvenlik kontrol için durmanızı istiyor. Otomatik ateş açılmadı.","Die Wachen verlangen einen Halt zur Kontrolle. Automatisches Feuer wurde nicht eröffnet."),
            "ДОСТУП ЗАПРЕЩЁН · БЛОКИРОВКА"=>L(value,"ACCESS DENIED · LOCKDOWN","ERİŞİM REDDEDİLDİ · GÜVENLİK KİLİDİ","ZUGANG VERWEIGERT · ABRIEGELUNG"),
            "Во время глобальной тревоги гражданские коридоры временно закрыты."=>L(value,"Civilian corridors are temporarily closed during a global alert.","Genel alarm sırasında sivil koridorlar geçici olarak kapalıdır.","Während eines globalen Alarms sind zivile Korridore vorübergehend geschlossen."),
            "ДОСТУП ЗАПРЕЩЁН · РЕПУТАЦИЯ"=>L(value,"ACCESS DENIED · REPUTATION","ERİŞİM REDDEDİLDİ · İTİBAR","ZUGANG VERWEIGERT · RUF"),
            "Имперская служба допуска не подтверждает благонадёжность корабля."=>L(value,"The imperial clearance service cannot confirm the ship's reliability.","İmparatorluk izin hizmeti geminin güvenilirliğini doğrulamıyor.","Die imperiale Zugangsstelle bestätigt die Vertrauenswürdigkeit des Schiffes nicht."),
            "ДОСТУП ЗАПРЕЩЁН · НЕТ РАЗРЕШЕНИЯ"=>L(value,"ACCESS DENIED · NO PERMIT","ERİŞİM REDDEDİLDİ · İZİN YOK","ZUGANG VERWEIGERT · KEINE GENEHMIGUNG"),
            "Нужны гражданство, приглашение, торговое разрешение или сюжетный допуск."=>L(value,"Citizenship, an invitation, a trade permit or story clearance is required.","Vatandaşlık, davet, ticaret izni veya hikâye izni gerekir.","Staatsbürgerschaft, Einladung, Handelsgenehmigung oder Handlungsfreigabe erforderlich."),
            "Нужны гражданство, приглашение, принадлежность к патрулю или сюжетный допуск."=>L(value,"Citizenship, an invitation, patrol membership or story clearance is required.","Vatandaşlık, davet, devriye üyeliği veya hikâye izni gerekir.","Staatsbürgerschaft, Einladung, Patrouillenzugehörigkeit oder Handlungsfreigabe erforderlich."),
            "ДОСТУП ПОДТВЕРЖДЁН"=>L(value,"ACCESS CONFIRMED","ERİŞİM ONAYLANDI","ZUGANG BESTÄTIGT"),
            "Проверка завершена. Пространственное кольцо может быть активировано."=>L(value,"Inspection complete. The spatial ring can be activated.","Kontrol tamamlandı. Uzamsal halka etkinleştirilebilir.","Kontrolle abgeschlossen. Der Raumring kann aktiviert werden."),
            "КОРИДОР ЗАКРЫТ"=>L(value,"CORRIDOR CLOSED","KORİDOR KAPALI","KORRIDOR GESCHLOSSEN"),
            "Завершите текущую операцию Гильдии шпионов."=>L(value,"Complete the current Spy Guild operation.","Casuslar Loncasının mevcut operasyonunu tamamlayın.","Schließe die aktuelle Operation der Spionengilde ab."),
            "СОПРОВОЖДЕНИЕ ЛИНЫ"=>L(value,"ESCORTING LINA","LİNA'YA REFAKAT","LINA BEGLEITEN"),
            "Сначала сопроводите Лину в Дом будущего."=>L(value,"First escort Lina to the House of the Future.","Önce Lina'ya Geleceğin Evine kadar refakat edin.","Begleite Lina zuerst zum Haus der Zukunft."),
            "КУРЬЕРСКИЙ ДОПУСК"=>L(value,"COURIER CLEARANCE","KURYE İZNİ","KURIERFREIGABE"),
            "Пропуск действителен для этого сектора."=>L(value,"The pass is valid for this sector.","Geçiş izni bu sektör için geçerlidir.","Der Pass gilt für diesen Sektor."),
            "ВРАТА ОТКЛЮЧЕНЫ"=>L(value,"GATE OFFLINE","GEÇİT DEVRE DIŞI","TOR AUSSER BETRIEB"),
            "Стабилизаторы орбитальных ворот разрушены. Проход невозможен до ремонта."=>L(value,"The orbital gate stabilizers are destroyed. Transit is unavailable until repairs are completed.","Yörünge geçidinin dengeleyicileri yok edildi. Onarım yapılana kadar geçiş mümkün değil.","Die Stabilisatoren des Orbitaltors sind zerstört. Bis zur Reparatur ist kein Übergang möglich."),
            "Подождите, пока капсула Лины подлетит к кольцу."=>L(value,"Wait for Lina's capsule to reach the ring.","Lina'nın kapsülünün halkaya ulaşmasını bekleyin.","Warte, bis Linas Kapsel den Ring erreicht."),
            "ЗАПАДНЫЙ АГРАРНЫЙ ЩИТ"=>L(value,"WESTERN AGRARIAN SHIELD","BATI TARIM KALKANI","WESTLICHER AGRARSCHILD"),
            "ВОСТОЧНЫЙ РЕСУРСНЫЙ ЩИТ"=>L(value,"EASTERN RESOURCE SHIELD","DOĞU KAYNAK KALKANI","ÖSTLICHER RESSOURCENSCHILD"),
            "СЕВЕРНЫЙ КРИОГЕННЫЙ ЩИТ"=>L(value,"NORTHERN CRYOGENIC SHIELD","KUZEY KRİYOJENİK KALKAN","NÖRDLICHER KRYOGENER SCHILD"),
            "ГЛАВНЫЙ ИМПЕРСКИЙ ЩИТ"=>L(value,"MAIN IMPERIAL SHIELD","ANA İMPARATORLUK KALKANI","IMPERIALER HAUPTSCHILD"),
            "Защитный сектор биомассового коридора и точка быстрого реагирования на западном направлении."=>L(value,"A defensive sector of the biomass corridor and a rapid-response point on the western approach.","Biyokütle koridorunun savunma sektörü ve batı yönündeki hızlı müdahale noktası.","Ein Schutzsektor des Biomassekorridors und ein schneller Eingreifpunkt im Westen."),
            "Защитный сектор рудного коридора, промышленных и грузовых направлений Империи."=>L(value,"A defensive sector for the Empire's ore corridor, industrial routes and cargo lanes.","İmparatorluğun cevher koridorunu, sanayi ve yük yollarını koruyan savunma sektörü.","Ein Schutzsektor für den Erzkorridor sowie die Industrie- und Frachtrouten des Imperiums."),
            "Контролируемый проход между ледяными резервуарами и внутренними поясами столицы."=>L(value,"A controlled passage between the ice reserves and the capital's inner belts.","Buz rezervleri ile başkentin iç kuşakları arasındaki kontrollü geçiş.","Ein kontrollierter Durchgang zwischen den Eisreserven und den inneren Gürteln der Hauptstadt."),
            "Главный контролируемый проход между внешними владениями и внутренними секторами Империи."=>L(value,"The main controlled passage between the Empire's outer holdings and inner sectors.","İmparatorluğun dış bölgeleri ile iç sektörleri arasındaki ana kontrollü geçiş.","Der kontrollierte Hauptdurchgang zwischen den äußeren Besitzungen und den inneren Sektoren des Imperiums."),
            "Контролируемый проход к внутренним секторам Империи."=>L(value,"A controlled passage to the Empire's inner sectors.","İmparatorluğun iç sektörlerine açılan kontrollü geçiş.","Ein kontrollierter Durchgang zu den inneren Sektoren des Imperiums."),
            _=>value??string.Empty
        };
    }
}

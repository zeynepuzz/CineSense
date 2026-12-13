using CineSense.Common;

namespace CineSense.Data.Seed;

// Uygulama ilk açıldığında veritabanına yüklenen örnek veriler.
// TMDB anahtarı olmadan da sistemin çalışmasını ve önerilerin anlamlı olmasını sağlar.
// TMDB anahtarı girilince yönetici panelinden "TMDB Senkronize Et" ile poster ve
// güncel bilgiler TMDB'den çekilir.

public record SeedGenre(int TmdbId, string Name);

public record SeedTitle(int TmdbId, string Name, TitleType Type, int Year, int Length,
    string Overview, int[] Genres, string Director, string[] Cast);

public static class SeedData
{
    public static readonly SeedGenre[] Genres =
    {
        new(28, "Aksiyon"), new(12, "Macera"), new(16, "Animasyon"), new(35, "Komedi"),
        new(80, "Suç"), new(99, "Belgesel"), new(18, "Dram"), new(10751, "Aile"),
        new(14, "Fantastik"), new(36, "Tarih"), new(27, "Korku"), new(10402, "Müzik"),
        new(9648, "Gizem"), new(10749, "Romantik"), new(878, "Bilim Kurgu"),
        new(53, "Gerilim"), new(10752, "Savaş"), new(37, "Western")
    };

    // Length: film için dakika, dizi için sezon sayısı
    public static readonly SeedTitle[] Titles =
    {
        new(278, "Esaretin Bedeli", TitleType.Film, 1994, 142, "Haksız yere hapse giren bir bankacının umudunu kaybetmeden geçen yılları.", new[] { 18, 80 }, "Frank Darabont", new[] { "Tim Robbins", "Morgan Freeman", "Bob Gunton" }),
        new(238, "Baba", TitleType.Film, 1972, 175, "Güçlü bir mafya ailesinin liderliğinin babadan oğula geçişi.", new[] { 18, 80 }, "Francis Ford Coppola", new[] { "Marlon Brando", "Al Pacino", "James Caan" }),
        new(155, "Kara Şövalye", TitleType.Film, 2008, 152, "Batman, şehri kaosa sürükleyen Joker ile yüzleşir.", new[] { 28, 80, 18 }, "Christopher Nolan", new[] { "Christian Bale", "Heath Ledger", "Aaron Eckhart" }),
        new(27205, "Başlangıç", TitleType.Film, 2010, 148, "Rüyalara girip fikir çalan bir ekip, bu kez bir fikri yerleştirmeye çalışır.", new[] { 28, 878, 12 }, "Christopher Nolan", new[] { "Leonardo DiCaprio", "Joseph Gordon-Levitt", "Elliot Page" }),
        new(157336, "Yıldızlararası", TitleType.Film, 2014, 169, "Dünya yaşanmaz hale gelirken bir grup astronot yeni bir yuva arar.", new[] { 12, 18, 878 }, "Christopher Nolan", new[] { "Matthew McConaughey", "Anne Hathaway", "Jessica Chastain" }),
        new(1124, "Prestij", TitleType.Film, 2006, 130, "İki rakip sihirbazın tehlikeli boyutlara varan rekabeti.", new[] { 18, 9648, 878 }, "Christopher Nolan", new[] { "Hugh Jackman", "Christian Bale", "Scarlett Johansson" }),
        new(872585, "Oppenheimer", TitleType.Film, 2023, 180, "Atom bombasının geliştirilmesinde rol oynayan fizikçinin hikâyesi.", new[] { 18, 36 }, "Christopher Nolan", new[] { "Cillian Murphy", "Emily Blunt", "Robert Downey Jr." }),
        new(550, "Dövüş Kulübü", TitleType.Film, 1999, 139, "Uykusuzluk çeken bir adam, gizli bir dövüş kulübünün içine çekilir.", new[] { 18 }, "David Fincher", new[] { "Brad Pitt", "Edward Norton", "Helena Bonham Carter" }),
        new(807, "Yedi", TitleType.Film, 1995, 127, "İki dedektif, yedi ölümcül günahı konu alan bir seri katili arar.", new[] { 80, 9648, 53 }, "David Fincher", new[] { "Brad Pitt", "Morgan Freeman", "Kevin Spacey" }),
        new(680, "Ucuz Roman", TitleType.Film, 1994, 154, "Los Angeles'ta birbirine bağlanan suç hikâyeleri.", new[] { 53, 80 }, "Quentin Tarantino", new[] { "John Travolta", "Uma Thurman", "Samuel L. Jackson" }),
        new(68718, "Zincirsiz", TitleType.Film, 2012, 165, "Özgürlüğüne kavuşan bir köle, eşini kurtarmak için yola çıkar.", new[] { 18, 37 }, "Quentin Tarantino", new[] { "Jamie Foxx", "Christoph Waltz", "Leonardo DiCaprio" }),
        new(13, "Forrest Gump", TitleType.Film, 1994, 142, "Saf kalpli bir adamın gözünden Amerikan tarihinin onlarca yılı.", new[] { 35, 18, 10749 }, "Robert Zemeckis", new[] { "Tom Hanks", "Robin Wright", "Gary Sinise" }),
        new(105, "Geleceğe Dönüş", TitleType.Film, 1985, 116, "Bir genç, zaman makinesiyle yanlışlıkla geçmişe gider.", new[] { 12, 35, 878 }, "Robert Zemeckis", new[] { "Michael J. Fox", "Christopher Lloyd", "Lea Thompson" }),
        new(603, "Matrix", TitleType.Film, 1999, 136, "Bir bilgisayar korsanı, yaşadığı dünyanın bir simülasyon olduğunu öğrenir.", new[] { 28, 878 }, "Lana Wachowski", new[] { "Keanu Reeves", "Laurence Fishburne", "Carrie-Anne Moss" }),
        new(496243, "Parazit", TitleType.Film, 2019, 132, "Yoksul bir aile, zengin bir ailenin hayatına sızar.", new[] { 35, 53, 18 }, "Bong Joon-ho", new[] { "Song Kang-ho", "Lee Sun-kyun", "Cho Yeo-jeong" }),
        new(129, "Ruhların Kaçışı", TitleType.Film, 2001, 125, "Küçük bir kız, ruhlar dünyasında ailesini kurtarmaya çalışır.", new[] { 16, 10751, 14 }, "Hayao Miyazaki", new[] { "Rumi Hiiragi", "Miyu Irino", "Mari Natsuki" }),
        new(244786, "Whiplash", TitleType.Film, 2014, 106, "Genç bir davulcu ile acımasız hocası arasındaki mücadele.", new[] { 18, 10402 }, "Damien Chazelle", new[] { "Miles Teller", "J.K. Simmons", "Melissa Benoist" }),
        new(313369, "Aşıklar Şehri", TitleType.Film, 2016, 128, "Bir caz piyanisti ile oyuncu adayı bir kadının aşk hikâyesi.", new[] { 35, 18, 10749, 10402 }, "Damien Chazelle", new[] { "Ryan Gosling", "Emma Stone", "John Legend" }),
        new(475557, "Joker", TitleType.Film, 2019, 122, "Toplumdan dışlanan bir komedyenin karanlık dönüşümü.", new[] { 80, 53, 18 }, "Todd Phillips", new[] { "Joaquin Phoenix", "Robert De Niro", "Zazie Beetz" }),
        new(597, "Titanik", TitleType.Film, 1997, 194, "Batmaya mahkum bir gemide farklı sınıflardan iki gencin aşkı.", new[] { 18, 10749 }, "James Cameron", new[] { "Leonardo DiCaprio", "Kate Winslet", "Billy Zane" }),
        new(19995, "Avatar", TitleType.Film, 2009, 162, "Bir asker, Pandora gezegeninde yerli halkın yanında yer alır.", new[] { 28, 12, 14, 878 }, "James Cameron", new[] { "Sam Worthington", "Zoe Saldana", "Sigourney Weaver" }),
        new(98, "Gladyatör", TitleType.Film, 2000, 155, "İhanete uğrayan bir general, gladyatör olarak intikam peşine düşer.", new[] { 28, 18, 12 }, "Ridley Scott", new[] { "Russell Crowe", "Joaquin Phoenix", "Connie Nielsen" }),
        new(120, "Yüzüklerin Efendisi: Yüzük Kardeşliği", TitleType.Film, 2001, 178, "Bir hobbit, güçlü bir yüzüğü yok etmek için tehlikeli bir yolculuğa çıkar.", new[] { 12, 14, 28 }, "Peter Jackson", new[] { "Elijah Wood", "Ian McKellen", "Viggo Mortensen" }),
        new(122, "Yüzüklerin Efendisi: Kralın Dönüşü", TitleType.Film, 2003, 201, "Orta Dünya'nın kaderini belirleyecek son savaş.", new[] { 12, 14, 28 }, "Peter Jackson", new[] { "Elijah Wood", "Viggo Mortensen", "Ian McKellen" }),
        new(274, "Kuzuların Sessizliği", TitleType.Film, 1991, 118, "Genç bir FBI ajanı, bir seri katili yakalamak için başka bir katilden yardım ister.", new[] { 80, 18, 53 }, "Jonathan Demme", new[] { "Jodie Foster", "Anthony Hopkins", "Scott Glenn" }),
        new(424, "Schindler'in Listesi", TitleType.Film, 1993, 195, "Bir iş adamı, savaş sırasında binlerce insanın hayatını kurtarır.", new[] { 18, 36, 10752 }, "Steven Spielberg", new[] { "Liam Neeson", "Ben Kingsley", "Ralph Fiennes" }),
        new(497, "Yeşil Yol", TitleType.Film, 1999, 189, "Bir gardiyan, idam mahkumu olan sıra dışı bir adamla tanışır.", new[] { 14, 18, 80 }, "Frank Darabont", new[] { "Tom Hanks", "Michael Clarke Duncan", "David Morse" }),
        new(862, "Oyuncak Hikayesi", TitleType.Film, 1995, 81, "Bir çocuğun oyuncakları, sahipleri yokken canlanır.", new[] { 16, 12, 35, 10751 }, "John Lasseter", new[] { "Tom Hanks", "Tim Allen", "Don Rickles" }),
        new(14160, "Yukarı Bak", TitleType.Film, 2009, 96, "Yaşlı bir adam, evine bağladığı balonlarla hayalindeki yere uçar.", new[] { 16, 35, 10751, 12 }, "Pete Docter", new[] { "Ed Asner", "Jordan Nagai", "Christopher Plummer" }),
        new(354912, "Coco", TitleType.Film, 2017, 105, "Müzik tutkunu bir çocuk, ölüler diyarında ailesinin geçmişini keşfeder.", new[] { 10751, 16, 10402, 12 }, "Lee Unkrich", new[] { "Anthony Gonzalez", "Gael García Bernal", "Benjamin Bratt" }),
        new(10681, "WALL·E", TitleType.Film, 2008, 98, "Terk edilmiş Dünya'da yalnız kalan bir temizlik robotunun hikâyesi.", new[] { 16, 10751, 878 }, "Andrew Stanton", new[] { "Ben Burtt", "Elissa Knight", "Jeff Garlin" }),
        new(438631, "Dune: Çöl Gezegeni", TitleType.Film, 2021, 155, "Genç bir soylu, evrenin en değerli kaynağının bulunduğu çöl gezegenine gider.", new[] { 878, 12 }, "Denis Villeneuve", new[] { "Timothée Chalamet", "Rebecca Ferguson", "Oscar Isaac" }),
        new(299534, "Yenilmezler: Son Oyun", TitleType.Film, 2019, 181, "Kahramanlar, evrenin yarısını geri getirmek için son kez birleşir.", new[] { 12, 878, 28 }, "Anthony Russo", new[] { "Robert Downey Jr.", "Chris Evans", "Scarlett Johansson" }),
        new(1396, "Breaking Bad", TitleType.Dizi, 2008, 5, "Kanser teşhisi konan bir kimya öğretmeni uyuşturucu dünyasına girer.", new[] { 18, 80 }, "Vince Gilligan", new[] { "Bryan Cranston", "Aaron Paul", "Anna Gunn" }),
        new(60059, "Better Call Saul", TitleType.Dizi, 2015, 6, "Küçük işlerle uğraşan bir avukatın suç dünyasına kayışı.", new[] { 18, 80 }, "Vince Gilligan", new[] { "Bob Odenkirk", "Rhea Seehorn", "Jonathan Banks" }),
        new(1399, "Taht Oyunları", TitleType.Dizi, 2011, 8, "Soylu aileler, Demir Taht için kanlı bir mücadeleye girer.", new[] { 18, 14, 12 }, "David Benioff", new[] { "Emilia Clarke", "Kit Harington", "Peter Dinklage" }),
        new(66732, "Stranger Things", TitleType.Dizi, 2016, 4, "Küçük bir kasabada kaybolan bir çocuğun ardından gizemli olaylar başlar.", new[] { 18, 9648, 878 }, "Duffer Kardeşler", new[] { "Millie Bobby Brown", "Finn Wolfhard", "Winona Ryder" }),
        new(70523, "Dark", TitleType.Dizi, 2017, 3, "Bir kasabada kaybolan çocuklar, dört ailenin zamanla bağlantılı sırlarını ortaya çıkarır.", new[] { 80, 18, 9648, 878 }, "Baran bo Odar", new[] { "Louis Hofmann", "Lisa Vicari", "Oliver Masucci" }),
        new(87108, "Chernobyl", TitleType.Dizi, 2019, 1, "1986 nükleer felaketinin ve ardından yaşananların hikâyesi.", new[] { 18, 36 }, "Johan Renck", new[] { "Jared Harris", "Stellan Skarsgård", "Emily Watson" }),
        new(19885, "Sherlock", TitleType.Dizi, 2010, 4, "Ünlü dedektif ve yardımcısı Watson, modern Londra'da davaları çözer.", new[] { 80, 18, 9648 }, "Steven Moffat", new[] { "Benedict Cumberbatch", "Martin Freeman", "Una Stubbs" }),
        new(2316, "The Office", TitleType.Dizi, 2005, 9, "Bir kağıt şirketi ofisinde geçen günlük hayatın komik belgeseli.", new[] { 35 }, "Greg Daniels", new[] { "Steve Carell", "Rainn Wilson", "John Krasinski" }),
        new(1668, "Friends", TitleType.Dizi, 1994, 10, "New York'ta yaşayan altı arkadaşın komik ve duygusal hayatları.", new[] { 35, 18 }, "David Crane", new[] { "Jennifer Aniston", "Courteney Cox", "Matthew Perry" }),
        new(93405, "Squid Game", TitleType.Dizi, 2021, 2, "Borç batağındaki insanlar, ölümcül çocuk oyunlarında büyük ödül için yarışır.", new[] { 28, 9648, 18 }, "Hwang Dong-hyuk", new[] { "Lee Jung-jae", "Park Hae-soo", "Jung Ho-yeon" }),
        new(71446, "La Casa de Papel", TitleType.Dizi, 2017, 5, "Profesör lakaplı bir dahi, büyük bir soygun planlar.", new[] { 80, 18 }, "Álex Pina", new[] { "Úrsula Corberó", "Álvaro Morte", "Itziar Ituño" }),
        new(42009, "Black Mirror", TitleType.Dizi, 2011, 6, "Teknolojinin karanlık yüzünü anlatan bağımsız hikâyeler.", new[] { 878, 18, 53 }, "Charlie Brooker", new[] { "Bryce Dallas Howard", "Daniel Kaluuya", "Hayley Atwell" }),
        new(46648, "True Detective", TitleType.Dizi, 2014, 4, "Dedektifler, yıllara yayılan karanlık bir cinayet soruşturmasını yürütür.", new[] { 80, 18, 9648 }, "Nic Pizzolatto", new[] { "Matthew McConaughey", "Woody Harrelson", "Michelle Monaghan" }),
    };

    // Örnek kullanıcı adları (öneri sisteminin çalışması için puan verecekler)
    public static readonly string[] FakeUserNames =
    {
        "ayse", "mehmet", "elif", "can", "zehra", "burak", "deniz", "emre", "selin", "kerem",
        "irem", "mert", "ceren", "onur", "gizem", "baris", "ece", "kaan", "melis", "tolga",
        "derya", "serkan", "asli", "umut", "pinar", "hakan", "nazli", "oguz", "busra", "cem",
        "seda", "volkan", "ipek", "arda", "sena", "alp", "duygu", "eren", "yasemin", "berk",
        // Aynı isimli kişiler: Kullanıcı adı benzersiz olduğu için her biri farklı bir ad seçmiştir (zeynep_k, zeynep_34...)
        "zeynep_k", "zeynepyildiz", "zeynep_34", "ayse_sinema", "aysekaraca", "mehmet_k", "mehmetcan",
        "elif_film", "elifnur", "can_dizi", "burak_y", "selin_k", "emre_sinefil", "deniz_06"
    };

    // Örnek kullanıcıların ad soyadları (FakeUserNames ile aynı sırada)
    public static readonly string[] FakeFullNames =
    {
        "Ayşe Yılmaz", "Mehmet Kaya", "Elif Demir", "Can Şahin", "Zehra Çelik", "Burak Yıldız", "Deniz Aydın", "Emre Öztürk", "Selin Arslan", "Kerem Doğan",
        "İrem Kılıç", "Mert Aslan", "Ceren Çetin", "Onur Kara", "Gizem Koç", "Barış Kurt", "Ece Özdemir", "Kaan Polat", "Melis Şimşek", "Tolga Erdoğan",
        "Derya Güneş", "Serkan Yalçın", "Aslı Tekin", "Umut Bulut", "Pınar Korkmaz", "Hakan Aksoy", "Nazlı Uçar", "Oğuz Avcı", "Büşra Akın", "Cem Turan",
        "Seda Ateş", "Volkan Bozkurt", "İpek Erkan", "Arda Güler", "Sena Işık", "Alp Keskin", "Duygu Sezer", "Eren Tunç", "Yasemin Uysal", "Berk Varol",
        "Zeynep Kaya", "Zeynep Yıldız", "Zeynep Aydın", "Ayşe Demir", "Ayşe Karaca", "Mehmet Koç", "Mehmet Can Arslan",
        "Elif Şahin", "Elif Nur Çelik", "Can Öztürk", "Burak Yılmaz", "Selin Kara", "Emre Aksoy", "Deniz Yalçın"
    };
}

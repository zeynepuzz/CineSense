namespace CineSense.Common;

// Projede kullanılan sabit değer listeleri (enum).
// Veritabanında sayı olarak saklanır.

public enum TitleType { Film = 0, Dizi = 1 }

public enum UserRole { Uye = 0, Admin = 1 }

public enum PersonRole { Oyuncu = 0, Yonetmen = 1 }

public enum Sentiment { Bilinmiyor = 0, Olumlu = 1, Olumsuz = 2 }

public enum ReportStatus { Bekliyor = 0, Incelendi = 1 }

public enum ListType { Izlediklerim = 0, Izleyeceklerim = 1, Ozel = 2 }

public enum ActivityType { Puanladi = 0, Yorumladi = 1, ListeyeEkledi = 2, TakipEtti = 3 }

public enum NotificationType { YeniTakipci = 0, YorumBegeni = 1, ListeBegeni = 2, YeniYorum = 3 }

public enum LogLevelType { Bilgi = 0, Uyari = 1, Hata = 2 }

public enum SortOption { Puan = 0, Populerlik = 1, Tarih = 2 }

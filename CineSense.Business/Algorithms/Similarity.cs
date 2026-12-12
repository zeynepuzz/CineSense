namespace CineSense.Business.Algorithms;

// İçerik benzerliği (FG-27 "Buna benzerler")
//
// Her film bir özellik kümesiyle temsil edilir: türleri, yönetmeni ve ilk 5 oyuncusu.
// Örnek: { "g:28", "g:878", "d:15", "a:3", "a:7" }
// İki film arasındaki benzerlik Jaccard katsayısıyla ölçülür:
//   Benzerlik = ortak özellik sayısı / toplam farklı özellik sayısı   (0 ile 1 arası)
public static class Similarity
{
    public static double Jaccard(HashSet<string> a, HashSet<string> b)
    {
        if (a.Count == 0 || b.Count == 0) return 0;
        int common = a.Count(x => b.Contains(x));
        int union = a.Count + b.Count - common;
        return (double)common / union;
    }
}

using System.Globalization;

namespace CineSense.Business.Algorithms;

// Naive Bayes metin sınıflandırıcı (FG-15 spoiler tespiti, FG-17 duygu analizi)
//
// Fikir: Eğitim cümlelerinde her kelimenin "evet" (örn. spoiler) ve "hayır" sınıfında
// kaç kez geçtiğini sayarız. Yeni bir cümle geldiğinde kelimelerinin bu sayılara göre
// hangi sınıfa daha çok benzediğini hesaplarız.
//
// P(sınıf | cümle) ∝ P(sınıf) × P(kelime1 | sınıf) × P(kelime2 | sınıf) × ...
public class NaiveBayesClassifier
{
    // Her sınıf için: kelime -> geçme sayısı
    private readonly Dictionary<string, int> _yesWords = new();
    private readonly Dictionary<string, int> _noWords = new();
    private readonly HashSet<string> _vocabulary = new();
    private int _yesWordTotal, _noWordTotal;   // sınıftaki toplam kelime sayısı
    private int _yesDocs, _noDocs;             // sınıftaki cümle sayısı

    // Eğitim: (metin, etiket) çiftlerinden kelime sayılarını çıkarır
    public void Train(IEnumerable<(string Text, bool Label)> samples)
    {
        foreach (var (text, label) in samples)
        {
            var words = Tokenize(text);
            if (label) _yesDocs++; else _noDocs++;

            foreach (var w in words)
            {
                _vocabulary.Add(w);
                if (label)
                {
                    _yesWords[w] = _yesWords.GetValueOrDefault(w) + 1;
                    _yesWordTotal++;
                }
                else
                {
                    _noWords[w] = _noWords.GetValueOrDefault(w) + 1;
                    _noWordTotal++;
                }
            }
        }
    }

    // Metnin "evet" sınıfına ait olma olasılığını (0-1) döndürür
    public double PredictProbability(string text)
    {
        if (_yesDocs == 0 || _noDocs == 0) return 0.5;

        // Çarpım çok küçük sayılar üreteceği için logaritma ile toplama yapıyoruz
        double logYes = Math.Log((double)_yesDocs / (_yesDocs + _noDocs));
        double logNo = Math.Log((double)_noDocs / (_yesDocs + _noDocs));
        int v = _vocabulary.Count;

        foreach (var w in Tokenize(text))
        {
            if (!_vocabulary.Contains(w)) continue;   // Hiç görülmemiş kelimeyi atla
            // Laplace düzeltmesi (+1): hiç geçmeyen kelime olasılığı sıfırlamasın
            logYes += Math.Log((_yesWords.GetValueOrDefault(w) + 1.0) / (_yesWordTotal + v));
            logNo += Math.Log((_noWords.GetValueOrDefault(w) + 1.0) / (_noWordTotal + v));
        }

        // Log değerlerinden olasılığa dönüş: P(evet) = 1 / (1 + e^(logNo - logYes))
        return 1.0 / (1.0 + Math.Exp(logNo - logYes));
    }

    // Metni küçük harfe çevirip kelimelere ayırır
    public static List<string> Tokenize(string text)
    {
        var lower = text.ToLower(new CultureInfo("tr-TR"));
        var words = new List<string>();
        var current = new System.Text.StringBuilder();
        foreach (char c in lower)
        {
            if (char.IsLetter(c)) current.Append(c);
            else if (current.Length > 0) { words.Add(current.ToString()); current.Clear(); }
        }
        if (current.Length > 0) words.Add(current.ToString());
        return words.Where(w => w.Length > 1).ToList();
    }
}

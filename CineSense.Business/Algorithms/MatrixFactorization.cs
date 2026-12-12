namespace CineSense.Business.Algorithms;

// Matrix Factorization ile puan tahmini (FG-26)
//
// Fikir: Her kullanıcıyı ve her filmi K adet gizli özellikten oluşan bir vektörle temsil ederiz
// (örneğin "aksiyon sever mi", "dram ağırlıklı mı" gibi; model bunları kendisi öğrenir).
// Tahmin = genel ortalama + kullanıcı eğilimi + film eğilimi + (kullanıcı vektörü · film vektörü)
//
// Öğrenme: Stochastic Gradient Descent (SGD). Her bilinen puan için tahmin hatasını
// hesaplayıp vektörleri hatayı azaltacak yönde biraz düzeltiriz. Bunu birçok tur tekrarlarız.
// ENCAPSULATION: Modelin iç verileri (vektörler, eğilimler) private; dışarıya sadece Train ve Predict açık.
// IsTrained dışarıdan okunabilir ama sadece sınıfın içinden değiştirilebilir (private set).
public class MatrixFactorization
{
    private readonly int _factors;
    private readonly int _epochs;
    private readonly double _learningRate;
    private readonly double _regularization;

    private double _globalMean;
    private readonly Dictionary<int, double[]> _userVectors = new();
    private readonly Dictionary<int, double[]> _itemVectors = new();
    private readonly Dictionary<int, double> _userBias = new();
    private readonly Dictionary<int, double> _itemBias = new();

    public bool IsTrained { get; private set; }

    public MatrixFactorization(int factors = 8, int epochs = 60, double learningRate = 0.01, double regularization = 0.05)
    {
        _factors = factors;
        _epochs = epochs;
        _learningRate = learningRate;
        _regularization = regularization;
    }

    public void Train(List<(int UserId, int ItemId, double Score)> ratings)
    {
        if (ratings.Count == 0) return;
        var random = new Random(42);   // Sabit tohum: her çalıştırmada aynı sonuç
        _globalMean = ratings.Average(r => r.Score);

        // Vektörleri küçük rastgele değerlerle başlat
        foreach (var r in ratings)
        {
            if (!_userVectors.ContainsKey(r.UserId))
            {
                _userVectors[r.UserId] = RandomVector(random);
                _userBias[r.UserId] = 0;
            }
            if (!_itemVectors.ContainsKey(r.ItemId))
            {
                _itemVectors[r.ItemId] = RandomVector(random);
                _itemBias[r.ItemId] = 0;
            }
        }

        var data = ratings.ToList();
        for (int epoch = 0; epoch < _epochs; epoch++)
        {
            // Her turda verinin sırasını karıştır
            data = data.OrderBy(_ => random.Next()).ToList();

            foreach (var (userId, itemId, score) in data)
            {
                double error = score - Predict(userId, itemId);
                double[] u = _userVectors[userId];
                double[] i = _itemVectors[itemId];

                // Eğilimleri güncelle
                _userBias[userId] += _learningRate * (error - _regularization * _userBias[userId]);
                _itemBias[itemId] += _learningRate * (error - _regularization * _itemBias[itemId]);

                // Vektörleri güncelle
                for (int k = 0; k < _factors; k++)
                {
                    double uk = u[k];
                    u[k] += _learningRate * (error * i[k] - _regularization * uk);
                    i[k] += _learningRate * (error * uk - _regularization * i[k]);
                }
            }
        }
        IsTrained = true;
    }

    // Kullanıcının filme vereceği puanı tahmin eder (1-10 aralığında)
    public double Predict(int userId, int itemId)
    {
        double prediction = _globalMean;
        if (_userBias.TryGetValue(userId, out var ub)) prediction += ub;
        if (_itemBias.TryGetValue(itemId, out var ib)) prediction += ib;

        if (_userVectors.TryGetValue(userId, out var u) && _itemVectors.TryGetValue(itemId, out var i))
        {
            for (int k = 0; k < _factors; k++) prediction += u[k] * i[k];
        }
        return Math.Clamp(prediction, 1, 10);
    }

    // RMSE (Root Mean Square Error): Tahminlerin gerçek puanlardan ortalama sapması.
    // Ne kadar küçükse model o kadar iyi.
    public static double Rmse(IEnumerable<(double Actual, double Predicted)> pairs)
    {
        var list = pairs.ToList();
        if (list.Count == 0) return 0;
        return Math.Sqrt(list.Average(p => (p.Actual - p.Predicted) * (p.Actual - p.Predicted)));
    }

    private double[] RandomVector(Random random)
    {
        var v = new double[_factors];
        for (int k = 0; k < _factors; k++) v[k] = (random.NextDouble() - 0.5) * 0.1;
        return v;
    }
}

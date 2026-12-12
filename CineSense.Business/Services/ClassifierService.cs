using CineSense.Business.Algorithms;
using CineSense.Common;

namespace CineSense.Business.Services;

// Spoiler ve duygu sınıflandırıcılarını uygulama açılırken bir kez eğitir ve saklar.
// (Singleton olarak kaydedilir: tüm uygulama boyunca tek örnek kullanılır.)
public interface IClassifierService
{
    double GetSpoilerProbability(string text);   // FG-15
    Sentiment GetSentiment(string text);         // FG-17
    double GetSpoilerTestAccuracy();             // KK-07: test verisindeki doğruluk oranı
}

public class ClassifierService : IClassifierService
{
    private readonly NaiveBayesClassifier _spoilerModel = new();
    private readonly NaiveBayesClassifier _sentimentModel = new();

    public ClassifierService()
    {
        _spoilerModel.Train(TrainingData.SpoilerTrain);
        _sentimentModel.Train(TrainingData.SentimentTrain);
    }

    public double GetSpoilerProbability(string text) => _spoilerModel.PredictProbability(text);

    public Sentiment GetSentiment(string text)
    {
        double positive = _sentimentModel.PredictProbability(text);
        if (positive >= 0.6) return Sentiment.Olumlu;
        if (positive <= 0.4) return Sentiment.Olumsuz;
        return Sentiment.Bilinmiyor;   // Kararsız kalırsa
    }

    public double GetSpoilerTestAccuracy()
    {
        int correct = 0;
        foreach (var (text, label) in TrainingData.SpoilerTest)
        {
            bool predicted = GetSpoilerProbability(text) >= Constants.SpoilerThreshold;
            if (predicted == label) correct++;
        }
        return (double)correct / TrainingData.SpoilerTest.Length;
    }
}

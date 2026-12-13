using NeoRadar.PluginSdk.Weather;

namespace CoFranceLight.Tests.Fakes;

internal sealed class FakeWeatherApi : IWeatherApi
{
    public Metar? GetMetar(string icao) => null;

    public QnhReading? GetQnhAt(double latitude, double longitude) => null;

    public int? GetTransitionAltitudeAt(double latitude, double longitude) => null;

    public int? GetTransitionLevel(string icao) => null;
}

using Orbit.Core.Models;

namespace Orbit.Core.Services;

public interface ISettingsStore
{
    OrbitSettings Load();
    void Save(OrbitSettings settings);
}

using Models.Entities;
using System.Collections.Concurrent;

namespace ConveyorScada.Web.Services
{
    /// <summary>Останній стан кожного механізму за його MQTT-темою (Singleton: живе, поки працює застосунок).</summary>
    public class ActuatorStateCache
    {
        private readonly ConcurrentDictionary<string, ActuatorState> _states = new();

        public void Update(ActuatorState state)
        {
            _states[state.Topic] = state;
        }

        public List<ActuatorState> GetAll()
        {
            return _states.Values.ToList();
        }
    }
}

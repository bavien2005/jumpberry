using System.Threading.Tasks;
using Firebase;
using UnityEngine;

namespace PixelAdventure.Services
{
    public static class JumpberryFirebaseStartup
    {
        static Task<DependencyStatus> pending;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()=>pending=null;
        public static Task<DependencyStatus> EnsureAsync()=>pending??(pending=FirebaseApp.CheckAndFixDependenciesAsync());
    }
}

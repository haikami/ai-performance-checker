using UnityEngine;

namespace AiTools.Core
{
    public abstract class LlmProviderConfig : ScriptableObject
    {
        public abstract ILlmProvider CreateProvider();
    }
}

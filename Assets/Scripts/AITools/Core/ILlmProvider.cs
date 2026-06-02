using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace AiTools.Core
{
    public interface ILlmProvider
    {
        Task<string> Complete(string prompt, List<Object> context = null);
    }
}

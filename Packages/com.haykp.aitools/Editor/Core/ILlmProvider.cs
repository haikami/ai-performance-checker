using System.Threading.Tasks;

namespace AiTools.Core
{
    public interface ILlmProvider
    {
        Task<string> Complete(string prompt);
    }
}

using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Artigo33
{
    public sealed class ApiBuildValidation : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var development = (report.summary.options & BuildOptions.Development) != 0;
            try { ApiConfig.ConfiguredAddress(development); }
            catch (InvalidOperationException error) { throw new BuildFailedException(error.Message); }
        }
    }
}

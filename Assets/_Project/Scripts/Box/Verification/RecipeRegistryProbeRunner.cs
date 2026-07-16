using System;
using UnityEngine;
using Guishan.Execution;

namespace Guishan.Box.Verification
{
    /// <summary>
    /// Manual M2 Slice B probe. Attach to an empty scene GameObject only while verifying RecipeRegistry runtime consumption.
    /// </summary>
    public class RecipeRegistryProbeRunner : MonoBehaviour
    {
        private void Start()
        {
            Debug.Log("[m2_slice_b.recipe_registry_runtime] START");

            try
            {
                ExecutionEngineTests.RunRecipeRegistryRuntimeProbe();
                Debug.Log("[m2_slice_b.recipe_registry_runtime] SUCCESS");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[m2_slice_b.recipe_registry_runtime] FAIL: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }
    }
}

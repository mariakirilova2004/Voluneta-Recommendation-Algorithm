using Microsoft.AspNetCore.Mvc;
using Voluneta_Recommendation_Algorithm.Controllers;
using Voluneta_Recommendation_Algorithm.DemoData;
using Voluneta_Recommendation_Algorithm.Models;

namespace Voluneta.Recommendation.Tests.Controllers
{
    // Verifies the /Demo/NeuralEvaluation experiment selector returns the correct experiment's
    // formula/title based on the "experiment" query value, and defaults to Experiment 1.
    public class DemoControllerNeuralEvaluationTests
    {
        private static DemoController CreateController()
        {
            string root = FindModelArtifactsRoot();
            var modelProvider = new DemoModelProvider(root);
            var service = new DemoRecommendationService(modelProvider);
            var comparisonService = new DemoAllocationComparisonService(service);
            var neuralEvaluationArtifactLoader = new NeuralEvaluationArtifactLoader(root);
            return new DemoController(service, comparisonService, neuralEvaluationArtifactLoader);
        }

        private static string FindModelArtifactsRoot()
        {
            string contentRoot = AppDomain.CurrentDomain.BaseDirectory;
            var directory = new DirectoryInfo(contentRoot);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ModelArtifacts", "recommendation-model.json")))
            {
                directory = directory.Parent;
            }

            if (directory == null)
            {
                throw new DirectoryNotFoundException("Could not locate ModelArtifacts/recommendation-model.json from test output directory.");
            }

            return directory.FullName;
        }

        [Fact]
        public void NeuralEvaluation_DefaultsToExperiment1()
        {
            var controller = CreateController();

            var result = Assert.IsType<ViewResult>(controller.NeuralEvaluation(experiment: null));
            var model = Assert.IsType<NeuralEvaluationViewModel>(result.Model);

            Assert.Equal("experiment1", model.SelectedExperiment);
            Assert.Contains("Experiment 1", model.ExperimentTitle);
        }

        [Fact]
        public void NeuralEvaluation_SelectsExperiment2()
        {
            var controller = CreateController();

            var result = Assert.IsType<ViewResult>(controller.NeuralEvaluation(experiment: "experiment2"));
            var model = Assert.IsType<NeuralEvaluationViewModel>(result.Model);

            Assert.Equal("experiment2", model.SelectedExperiment);
            Assert.Contains("Experiment 2", model.ExperimentTitle);
            Assert.Contains("InterestMatch*LocationMatch", model.TargetFormula);
        }
    }
}

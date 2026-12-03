using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfApp8.ViewModels
{
    public class ProbabilityItemViewModel
    {
        public string Name { get; }
        public double Probability { get; }  // 0..1

        public ProbabilityItemViewModel(string name, double probability)
        {
            Name = name;
            Probability = probability;
        }
    }
}

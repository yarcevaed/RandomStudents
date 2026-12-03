using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfApp8.Models
{
    public class Student
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; } = "";
    public Guid AcademicGroupId { get; set; }

    // Вес для адаптивного алгоритма (ТЗ §7.3)
    public double Weight { get; set; } = 1.0;

    public string FullName 
        {
            get => string.Join(" ", new[] { LastName, FirstName, MiddleName }
            .Where(p => !string.IsNullOrWhiteSpace(p)));
        }
        

    public string ShortName
    {
        get
        {
            var f = string.IsNullOrWhiteSpace(FirstName) ? "" : FirstName[..1] + ".";
            var m = string.IsNullOrWhiteSpace(MiddleName) ? "" : " " + MiddleName[..1] + ".";
            return $"{LastName} {f}{m}".Trim();
        }
    }
}
}

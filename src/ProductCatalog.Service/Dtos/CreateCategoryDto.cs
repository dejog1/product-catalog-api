using System.ComponentModel.DataAnnotations;

namespace ProductCatalog.Service.Dtos;

public class CreateCategoryDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }
}

namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class CategoryDto
    {
        public int Id { get; set; }
        public string CategoryDescription { get; set; } = string.Empty;
    }

    public class CreateCategoryDto
    {
        public string CategoryDescription { get; set; } = string.Empty;
    }

    public class UpdateCategoryDto
    {
        public string CategoryDescription { get; set; } = string.Empty;
    }
}
namespace MovieApi.DTOs.Read
{
    public class RoleDto
    {
        public int Id { get; set; }
        public int MovieId { get; set; }
        public int ActorId { get; set; }
        public string ActorName { get; set; } = string.Empty;
        public string? CharacterName { get; set; }
    }
}

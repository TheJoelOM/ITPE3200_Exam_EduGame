using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EduGameMVC.ViewModels;

/// <summary>
/// Form data for creating and editing an adventure.
/// </summary>
public class AdventureViewModel
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public List<int> SelectedSubjectIds { get; set; } = [];
    public IReadOnlyList<SelectListItem> SubjectOptions { get; set; } = [];
    public bool IsShared { get; set; }
}

/// <summary>
/// One adventure card in the adventure list.
/// </summary>
public class AdventureListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsShared { get; set; }
    public IReadOnlyList<string> SubjectNames { get; set; } = [];
}

/// <summary>
/// Everything the battle view needs to draw the game screen.
/// </summary>
public class BattleViewModel
{
    public EduGameMVC.Models.GameState Game { get; set; } = new();
    public EduGameMVC.Models.Question? CurrentQuestion { get; set; }
    public string AdventureName { get; set; } = string.Empty;
    public string MonsterName { get; set; } = string.Empty;
    public string MonsterImagePath { get; set; } = string.Empty;
    public int BestLevel { get; set; } = 1;
}

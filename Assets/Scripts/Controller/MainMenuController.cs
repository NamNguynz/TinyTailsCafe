using Godot;
using System;
using System.Threading.Tasks;

public partial class MainMenuController : Node2D
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
        GetNode<TextureButton>("MainBackground/MenuContainer/HBoxContainer/PlayButton").Pressed += PlayButtonPressed;
        GetNode<TextureButton>("MainBackground/MenuContainer/HBoxContainer/SettingButton").Pressed += SettingButtonPressed;
        GetNode<TextureButton>("MainBackground/MenuContainer/HBoxContainer2/HistoryButton").Pressed += HistoryButtonPressed;
        GetNode<TextureButton>("MainBackground/MenuContainer/HBoxContainer2/QuitButton").Pressed += QuitButtonPressed;
    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}


    // CHX LÀM: THÊM CHỨC NĂNG CHO NÚT
    private void PlayButtonPressed()
    {
        GD.Print("Starting Tiny Tails Café...");		
    }
    
    private void SettingButtonPressed()
    {
        GD.Print("Active Setting Pop Up");
    }

    private void HistoryButtonPressed()
    {
        GD.Print("Change to History Scene");
    }

    private async void QuitButtonPressed()
    {
        await Task.Delay(1000);
        GetTree().Quit();
    }
}

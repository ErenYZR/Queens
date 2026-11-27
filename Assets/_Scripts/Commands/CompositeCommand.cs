using System.Collections.Generic;

namespace Queens.Commands
{
	/// <summary>
	/// Birden fazla komutu tek bir hamle gibi paketler (ör. sürükleyerek çarpı koyma).
	/// Undo yapıldığında tüm sürükleme hamlesini tek seferde, ters sırayla geri alır.
	/// </summary>
	public class CompositeCommand : ICommand
	{
		private readonly List<ICommand> _commands = new List<ICommand>();

		public int Count => _commands.Count;

		public void AddAndExecute(ICommand command)
		{
			command.Execute();
			_commands.Add(command);
		}

		public void Execute()
		{
			for (int i = 0; i < _commands.Count; i++)
			{
				_commands[i].Execute();
			}
		}

		public void Undo()
		{
			// Geri alırken eklenme sırasının TERSİNDEN (sondan başa) geri alırız
			for (int i = _commands.Count - 1; i >= 0; i--)
			{
				_commands[i].Undo();
			}
		}
	}
}

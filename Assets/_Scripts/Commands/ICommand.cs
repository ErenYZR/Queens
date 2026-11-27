namespace Queens.Commands
{
	/// <summary>
	/// Command Pattern sözleşmesi. Her geri alınabilir eylem bu arayüzü uygular.
	/// </summary>
	public interface ICommand
	{
		void Execute();
		void Undo();
	}
}

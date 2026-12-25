// Compile separately from Check.cs (which has its own Main).
class PlayerRunner { static void Main() { PlayerCheck.Run(); PlayerInfoCheck.Run(); PlayerRelationsCheck.Run(); PlayerContractCheck.Run(); } }

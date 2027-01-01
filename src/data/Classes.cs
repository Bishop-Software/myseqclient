namespace myseq
{
	
	public class ProcessInfo
	{
		private int mProcessID;
		private string msCharName;
		public ProcessInfo(int ProcessID, string sCharName)
		{
			mProcessID = ProcessID;
			msCharName = sCharName;
		}

		public int ProcessID
		{
			get
			{
				return mProcessID;
			}
            set
            {
                mProcessID = value;
            }
		}
		public string sCharName
		{
			get
			{
				return msCharName;
			}
            set
            {
                msCharName = value;
            }
		}
	}


}

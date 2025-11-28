namespace freeload
{
    internal static class Program
    {
        /// <summary>
        /// FreeLoad - 轻量级工具箱
        /// </summary>
        [STAThread]
        static void Main()
        {
            // 确保只运行一个实例
            bool createdNew;
            using var mutex = new Mutex(true, "FreeLoad_SingleInstance", out createdNew);
            
            if (!createdNew)
            {
                MessageBox.Show("FreeLoad 已经在运行中！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ApplicationConfiguration.Initialize();
            Application.Run(new MainContext());
        }
    }
}
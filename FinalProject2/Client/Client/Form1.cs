using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Client
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }
        private const string ServerIp = "127.0.0.1";
        private const int Port = 6000;

        private void browse_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Title = "Select a file to compress";
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    textBox1.Text = openFileDialog.FileName;
                    status.Text = "File selected.";
                }
            }
        }
        private async void compress_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBox1.Text) || !File.Exists(textBox1.Text))
            {
                MessageBox.Show("Please select a valid file first.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SaveFileDialog saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.Title = "Save compressed file";
                saveFileDialog.Filter = "GZip File (*.gz)|*.gz|All Files (*.*)|*.*";
                saveFileDialog.FileName = Path.GetFileNameWithoutExtension(textBox1.Text) + "_compressed.gz";

                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    string savePath = saveFileDialog.FileName;
                    string originalFilePath = textBox1.Text;
                    compress.Enabled = false;
                    status.Text = "Connecting to server...";
                    bool success = await Task.Run(() => SendAndReceiveCompressedFile(originalFilePath, savePath));
                    if (success)
                    {
                        status.Text = "Compression successful!";
                        MessageBox.Show("File compressed and saved successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        status.Text = "Compression failed.";
                    }
                    compress.Enabled = true;
                }
            }
        }
        private bool SendAndReceiveCompressedFile(string filePath, string savePath)
        {
            try
            {
                using (TcpClient client = new TcpClient(ServerIp, Port))
                using (NetworkStream stream = client.GetStream())
                {
                    long fileSize = new FileInfo(filePath).Length;
                    byte[] sizeBuffer = BitConverter.GetBytes(fileSize);
                    stream.Write(sizeBuffer, 0, 8);

                    using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                    {
                        fs.CopyTo(stream);
                    }
                    byte[] compressedSizeBuffer = ReadFile(stream, 8);
                    long compressedSize = BitConverter.ToInt64(compressedSizeBuffer, 0);
                    using (FileStream fsOut = new FileStream(savePath, FileMode.Create, FileAccess.Write))
                    {
                        byte[] buffer = new byte[8192];
                        long remaining = compressedSize;
                        while (remaining > 0)
                        {
                            int toRead = (int)Math.Min(buffer.Length, remaining);
                            int read = stream.Read(buffer, 0, toRead);
                            if (read == 0) break;
                            fsOut.Write(buffer, 0, read);
                            remaining -= read;
                        }
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Connection error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
        private byte[] ReadFile(NetworkStream stream, int count)
        {
            byte[] buffer = new byte[count];
            int offset = 0;
            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);
                if (read == 0) throw new EndOfStreamException();
                offset += read;
            }
            return buffer;
        }
        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }
    }
}

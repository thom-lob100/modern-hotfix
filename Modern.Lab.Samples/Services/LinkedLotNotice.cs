using System;
using System.Windows.Forms;

namespace Modern.Lab.Samples.Services
{
    public sealed class LinkedLotNotice
    {
        private readonly Form form;
        private readonly Action<string> show;
        private readonly string noun;
        private string missingLot = string.Empty;
        private Form watchedWindow;

        public LinkedLotNotice(Form form, Action<string> show)
                : this(form, show, "Lot")
        {
        }

        public LinkedLotNotice(Form form, Action<string> show, string noun)
        {
            this.form = form;
            this.show = show;
            this.noun = noun;
            form.VisibleChanged += this.OnFormStateChanged;
            form.Resize += this.OnFormStateChanged;
            form.HandleDestroyed += this.OnFormHandleDestroyed;
        }

        public void Note(string lotId)
        {
            this.missingLot = lotId ?? string.Empty;
            this.ShowMissingLot();
        }

        public void Clear()
        {
            this.missingLot = string.Empty;
            this.WatchWindow(null);
        }

        private void ShowMissingLot()
        {
            if (this.missingLot.Length == 0)
            {
                this.WatchWindow(null);
                return;
            }

            Form window = this.form.TopLevelControl as Form;
            bool minimized = this.form.WindowState == FormWindowState.Minimized
                    || (window != null && window.WindowState == FormWindowState.Minimized);

            if (!this.form.Visible || minimized)
            {
                this.WatchWindow(window);
                return;
            }

            this.WatchWindow(null);
            string lotId = this.missingLot;
            this.missingLot = string.Empty;
            this.show(this.noun + " " + lotId + " was not found.");
        }

        private void Retry()
        {
            if (this.form.Visible && this.missingLot.Length > 0 && this.form.IsHandleCreated)
            {
                this.form.BeginInvoke(new MethodInvoker(this.ShowMissingLot));
            }
        }

        private void WatchWindow(Form window)
        {
            if (ReferenceEquals(this.watchedWindow, window))
            {
                return;
            }

            if (this.watchedWindow != null)
            {
                this.watchedWindow.Resize -= this.OnWatchedWindowResize;
            }

            this.watchedWindow = window;

            if (window != null)
            {
                window.Resize += this.OnWatchedWindowResize;
            }
        }

        private void OnWatchedWindowResize(object sender, EventArgs e)
        {
            this.Retry();
        }

        private void OnFormStateChanged(object sender, EventArgs e)
        {
            this.Retry();
        }

        private void OnFormHandleDestroyed(object sender, EventArgs e)
        {
            this.WatchWindow(null);
        }
    }
}

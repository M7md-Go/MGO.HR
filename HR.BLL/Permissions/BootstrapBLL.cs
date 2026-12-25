using System;
using HR.DAL;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.BLL
{
    /// <summary>Composition-root bootstrap: creates the MDB and applies the schema once.</summary>
    public static class BootstrapBLL
    {
        /// <summary>Creates the database file on first run; safe to call at every start.</summary>
        public static void EnsureDatabase()
        {
            try
            {
                AppContext.EnsureDataFolders();
            }
            catch (Exception dataFolderError)
            {
                throw new BusinessException(
                    "تعذر تجهيز مجلدات بيانات التطبيق. تأكد من صلاحية الكتابة في مجلد البيانات المحدد ثم أعد المحاولة.",
                    dataFolderError);
            }
            DbInitializer.EnsureInitialized();
        }
    }
}

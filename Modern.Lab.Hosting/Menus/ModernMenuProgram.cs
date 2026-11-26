using System;
using System.Data;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

using Microsoft.Win32.SafeHandles;

using Modern.Lab.Hosting.Schema;

namespace Modern.Lab.Hosting.Menus
{
    /// <summary>
    /// 메뉴 패널에서 연 메뉴 한 줄 — 메뉴 이름과 서버가 준 프로그램 파일(DLL) · 폼 이름을 담고, 그 폼을 찾아 만드는 일까지 한다(2026-11-26).
    /// 셸이 화면을 여는 방식은 <see cref="ModernMenuPanelForm.ProgramOpener"/> 가 정하고, 이 객체는 그 처리기에 건너간다.
    ///
    /// 파일은 실행 파일 폴더(<see cref="AppDomain.BaseDirectory"/>) 기준이고 그 폴더(하위 폴더 포함) 밖을 가리키면 읽지 않는다 — 서버 응답이
    /// 배포하지 않은 어셈블리를 실행하게 두지 않는다(코덱스 검토 2026-11-26). 정션 · 심볼릭 링크는 따라간 실제 경로로 다시 보고,
    /// 실제 경로를 확인할 수 없으면 열지 않는다 — 회사는 프로그램을 각 PC 로컬 폴더에 배포하므로 공유 폴더 실행은 다루지 않는다(사용자 2026-11-26).
    /// 이름 그대로 없으면 <c>.dll</c> → <c>.exe</c> 를 붙여 찾고, 읽은 어셈블리가 그 파일이 아니면(같은 이름의 다른 사본이 이미 읽혀 있으면)
    /// 열지 않는다 — 섀도 복사 호스트는 캐시 사본이 아니라 원본 경로로 대조한다. 폼 이름은 네임스페이스를 포함한 전체 이름이 먼저고,
    /// 없으면 클래스 이름만으로 찾는다(같은 이름이 둘이면 실패).
    /// </summary>
    public sealed class ModernMenuProgram
    {
        private Type formType;

        private ModernMenuProgram(string menuId, string menuName, string formName, string dllName, DataRow row)
        {
            this.MenuId = menuId;
            this.MenuName = menuName;
            this.FormName = formName;
            this.DllName = dllName;
            this.Row = row;
        }

        /// <summary>메뉴 키.</summary>
        public string MenuId { get; private set; }

        /// <summary>메뉴 이름 — 화면 제목으로 쓴다.</summary>
        public string MenuName { get; private set; }

        /// <summary>폼 이름 — 네임스페이스를 포함한 전체 이름 또는 클래스 이름.</summary>
        public string FormName { get; private set; }

        /// <summary>프로그램 파일 이름(DLL) — 실행 파일 폴더 기준.</summary>
        public string DllName { get; private set; }

        /// <summary>서버가 준 메뉴 행 그대로 — 실행 파라미터처럼 패널이 모르는 칸을 셸이 읽는 자리.</summary>
        public DataRow Row { get; private set; }

        /// <summary>폼 이름이 있는 메뉴인지 — 없으면 폴더다.</summary>
        public bool HasForm
        {
            get { return this.FormName.Length > 0; }
        }

        /// <summary>메뉴 행에서 읽는다. 칸이 없거나 비면 빈 글자다.</summary>
        public static ModernMenuProgram FromRow(DataRow row)
        {
            if (row == null)
            {
                throw new ArgumentNullException("row");
            }

            return new ModernMenuProgram(
                    Schemas.Menu.MenuId.Text(row),
                    Schemas.Menu.MenuNm.Text(row),
                    Schemas.Menu.FormNm.Text(row),
                    Schemas.Menu.DllNm.Text(row),
                    row);
        }

        /// <summary>프로그램 파일을 읽고 폼 형식을 찾는다 — 찾지 못하면 개발자가 읽을 원인 문구와 함께 예외를 던진다.</summary>
        public Type ResolveFormType()
        {
            if (this.formType != null)
            {
                return this.formType;
            }

            if (!this.HasForm)
            {
                throw new InvalidOperationException("Menu '" + this.MenuId + "' has no form name.");
            }

            Assembly assembly = this.LoadAssembly();
            this.formType = FindFormType(assembly, this.FormName);

            return this.formType;
        }

        /// <summary>폼의 새 인스턴스를 만든다 — 매개변수 없는 생성자를 부른다. 띄우는 일은 부르는 쪽이 한다.</summary>
        public Form CreateForm()
        {
            Type type = this.ResolveFormType();

            try
            {
                return (Form)Activator.CreateInstance(type);
            }
            catch (TargetInvocationException failure)
            {
                if (failure.InnerException != null)
                {
                    throw new InvalidOperationException(
                            "The constructor of " + type.FullName + " failed.", failure.InnerException);
                }

                throw;
            }
        }

        /// <summary>오류 창의 상세에 싣는 메뉴 정보 한 덩이.</summary>
        public string Describe()
        {
            return "Menu: " + this.MenuId + " (" + this.MenuName + ")" + Environment.NewLine
                    + "Form: " + this.FormName + Environment.NewLine
                    + "Program file: " + this.DllName + Environment.NewLine
                    + "Folder: " + AppDomain.CurrentDomain.BaseDirectory;
        }

        private Assembly LoadAssembly()
        {
            string fileName = this.DllName;

            if (fileName.Length == 0)
            {
                throw new InvalidOperationException("Menu '" + this.MenuId + "' has no program file name.");
            }

            string folder = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory);
            string requested = Path.GetFullPath(Path.Combine(folder, fileName));

            if (!IsInsideFolder(requested, folder))
            {
                throw new InvalidOperationException(
                        "Program file '" + fileName + "' is outside the program folder: " + requested);
            }

            string path = FindProgramFile(requested);

            if (path == null)
            {
                throw new FileNotFoundException("Program file not found: " + requested, requested);
            }

            string realFolder = FinalPath(folder);
            string realPath = FinalPath(path);

            if (realFolder == null || realPath == null)
            {
                throw new InvalidOperationException(
                        "Program file '" + fileName + "' could not be checked against the program folder: " + path);
            }

            if (!IsInsideFolder(realPath, realFolder))
            {
                throw new InvalidOperationException(
                        "Program file '" + fileName + "' points outside the program folder: " + realPath);
            }

            Assembly assembly = Assembly.LoadFrom(path);

            if (!IsSameFile(assembly.Location, path) && !IsSameFile(OriginalPath(assembly), path))
            {
                throw new InvalidOperationException(
                        "Another copy of " + assembly.GetName().Name + " is already loaded from '" + assembly.Location
                        + "', not from the program folder: " + path);
            }

            return assembly;
        }

        // 이름 그대로 → .dll → .exe 순으로 있는 파일 — 확장자 없이 온 이름도 실행 파일(.exe)까지 찾는다. 없으면 null.
        private static string FindProgramFile(string requested)
        {
            if (File.Exists(requested))
            {
                return requested;
            }

            if (File.Exists(requested + ".dll"))
            {
                return requested + ".dll";
            }

            if (File.Exists(requested + ".exe"))
            {
                return requested + ".exe";
            }

            return null;
        }

        // 경로가 폴더 안(하위 폴더 포함)인지 — 절대 경로 · ".." 로 밖을 가리키는 이름은 아니다.
        private static bool IsInsideFolder(string path, string folder)
        {
            string root = folder.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                    ? folder
                    : folder + Path.DirectorySeparatorChar;

            return path.StartsWith(root, StringComparison.OrdinalIgnoreCase);
        }

        // 어셈블리를 읽어 온 원본 파일 경로(CodeBase) — 섀도 복사(Shadow Copy)를 쓰는 호스트에서는 Location 이 캐시 사본을 가리키므로
        // 원본으로도 한 번 더 대조한다(코덱스 검토 2026-11-26). 동적 어셈블리 · 로컬 파일이 아닌 주소면 null.
        // CodeBase 는 경로 글자를 그대로 둔 file 주소라("%20" · 공백 · "#" 그대로) 앞머리 "file:///" 만 떼고 "/" 를 "\" 로 바꾼다 —
        // Uri 로 풀면 폴더 이름의 글자 "%20" 이 공백으로 바뀐다(EscapedCodeBase 도 글자 "%" 를 다시 감싸지 않는다).
        private static string OriginalPath(Assembly assembly)
        {
            return assembly.IsDynamic ? null : PathFromCodeBase(assembly.CodeBase ?? string.Empty);
        }

        private static string PathFromCodeBase(string codeBase)
        {
            if (!codeBase.StartsWith(LocalFilePrefix, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string path = codeBase.Substring(LocalFilePrefix.Length).Replace('/', Path.DirectorySeparatorChar);

            return path.Length >= 2 && char.IsLetter(path[0]) && path[1] == Path.VolumeSeparatorChar ? path : null;
        }

        private const string LocalFilePrefix = "file:///";

        // 읽힌 어셈블리가 확인한 그 파일인지 — 같은 이름의 다른 사본이 이미 읽혀 있으면 LoadFrom 이 그것을 돌려준다.
        // 둘 중 하나라도 실제 경로를 알 수 없으면 같은 파일로 보지 않는다.
        private static bool IsSameFile(string loadedFrom, string path)
        {
            if (string.IsNullOrEmpty(loadedFrom))
            {
                return false;
            }

            string left = FinalPath(loadedFrom);
            string right = FinalPath(path);

            return left != null && right != null && string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }

        // 정션 · 심볼릭 링크를 끝까지 따라간 실제 경로(드라이브 문자로 시작하는 로컬 경로). 알아낼 수 없거나 로컬 드라이브가 아니면 null 이다.
        private static string FinalPath(string path)
        {
            string root = Path.GetPathRoot(path) ?? string.Empty;
            string target = path.Length > root.Length
                    ? path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    : path;

            using (SafeFileHandle handle = CreateFile(
                    target, 0, FileShareAll, IntPtr.Zero, OpenExisting, FileFlagBackupSemantics, IntPtr.Zero))
            {
                if (handle.IsInvalid)
                {
                    return null;
                }

                StringBuilder buffer = new StringBuilder(1024);
                uint length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Capacity, 0);

                if (length >= buffer.Capacity)
                {
                    buffer.Capacity = (int)length + 1;
                    length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Capacity, 0);
                }

                if (length == 0 || length >= buffer.Capacity)
                {
                    return null;
                }

                string resolved = buffer.ToString(0, (int)length);
                string local = resolved.StartsWith(LongPathPrefix, StringComparison.Ordinal)
                        ? resolved.Substring(LongPathPrefix.Length)
                        : resolved;

                return local.Length >= 2 && char.IsLetter(local[0]) && local[1] == Path.VolumeSeparatorChar ? local : null;
            }
        }

        private const string LongPathPrefix = @"\\?\";

        private const uint FileShareAll = 0x00000007;
        private const uint OpenExisting = 3;
        private const uint FileFlagBackupSemantics = 0x02000000;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFile(
                string fileName,
                uint desiredAccess,
                uint shareMode,
                IntPtr securityAttributes,
                uint creationDisposition,
                uint flagsAndAttributes,
                IntPtr templateFile);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetFinalPathNameByHandle(
                SafeFileHandle file, StringBuilder filePath, uint filePathLength, uint flags);

        private static Type FindFormType(Assembly assembly, string formName)
        {
            Type exact = assembly.GetType(formName, false, true);

            if (exact != null && IsOpenableForm(exact))
            {
                return exact;
            }

            Type[] types;

            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException failure)
            {
                types = failure.Types;
            }

            Type found = null;

            foreach (Type type in types)
            {
                if (type == null || !IsOpenableForm(type))
                {
                    continue;
                }

                if (!string.Equals(type.Name, formName, StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(type.FullName, formName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (found != null)
                {
                    throw new InvalidOperationException(
                            "More than one form named '" + formName + "' in " + assembly.GetName().Name
                            + " (" + found.FullName + ", " + type.FullName + ") — use the full name.");
                }

                found = type;
            }

            if (found == null)
            {
                throw new InvalidOperationException(
                        "No form named '" + formName + "' in " + assembly.GetName().Name + ".");
            }

            return found;
        }

        private static bool IsOpenableForm(Type type)
        {
            return typeof(Form).IsAssignableFrom(type) && !type.IsAbstract
                    && type.GetConstructor(Type.EmptyTypes) != null;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using INF_OTOGE_API.Data;
using INF_OTOGE_API.Models.Users;
using Microsoft.AspNetCore.Http.Features;
using INF_OTOGE_API.Models.Logs;
using System.Text;
using MimeKit.Text;
using MimeKit;
using MailKit.Security;
using MailKit.Net.Smtp;
using INF_OTOGE_API.Request.Users;
using System.Net;
using INF_OTOGE_API.Response.Users;
using DotNetEnv;
using System.Security.Cryptography;
using INF_OTOGE_API.Response;
using System.Text.RegularExpressions;

namespace INF_OTOGE_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly InfApiContext _context;

        public UsersController(InfApiContext context)
        {
            _context = context;
        }
        readonly string USER_COOKIE_KEY = "COOKIE_ID";

        private string Ip => HttpContext.Features.Get<IHttpConnectionFeature>()?.LocalIpAddress?.ToString() ?? "";
        private Regex EMAIL_REGEX =
            new Regex("(?:[a-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\\.[a-z0-9!#$%&'*+/=?^_`{|}~-]+)*|\"(?:[\\x01-\\x08\\x0b\\x0c\\x0e-\\x1f\\x21\\x23-\\x5b\\x5d-\\x7f]|\\\\[\\x01-\\x09\\x0b\\x0c\\x0e-\\x7f])*\")@(?:(?:[a-z0-9](?:[a-z0-9-]*[a-z0-9])?\\.)+[a-z0-9](?:[a-z0-9-]*[a-z0-9])?|\\[(?:(?:(2(5[0-5]|[0-4][0-9])|1[0-9][0-9]|[1-9]?[0-9]))\\.){3}(?:(2(5[0-5]|[0-4][0-9])|1[0-9][0-9]|[1-9]?[0-9])|[a-z0-9-]*[a-z0-9]:(?:[\\x01-\\x08\\x0b\\x0c\\x0e-\\x1f\\x21-\\x5a\\x53-\\x7f]|\\\\[\\x01-\\x09\\x0b\\x0c\\x0e-\\x7f])+)\\])");

        [HttpGet("GetTest1")]
        public async Task<IActionResult> GetTest()
        {
            var test = "test";
            return Ok(new { test });
        }

        [HttpGet("GetTest2")]
        public async Task<IActionResult> GetTest2()
        {
            var test = "test";
            var test2 = "test2";
            return Ok(new { test, test2 });
        }

        /// <summary>
        /// ユーザー情報の取得(Cookie情報必須)
        /// </summary>
        /// <param name="getUserInfoReq"></param>
        /// <returns></returns>
        [HttpPost("GetUserInfo")]
        public async Task<IActionResult> GetUserInfo(GetUserInfoReq getUserInfoReq)
        {
            var cookie = await _context.UserCookies.FirstOrDefaultAsync(
                item => item.CookieId == getUserInfoReq.CookieId
                && item.ExprirationDate > DateTime.Now);

            if (cookie != null)
            {
                cookie.ExprirationDate = DateTime.Now.AddDays(7);
                var userInfo = await _context.UserInfos
                    .FirstOrDefaultAsync(userInfo => userInfo.UserId == cookie.UserId);
                if (userInfo == null)
                {
                    userInfo = new() { UserId = cookie.UserId };
                    await _context.UserInfos.AddAsync(userInfo);
                    await _context.SaveChangesAsync();
                }
                await _context.SaveChangesAsync();
                return await OkWithLog(userInfo, cookie.UserId);

            }

            return await BadWithLog("Cookie Error");
        }

        //[HttpPost("GetScoreData")]

        /// <summary>
        /// ユーザー新規作成
        /// </summary>
        /// <param name="signUpReq"></param>
        /// <returns></returns>
        [HttpPost("SignUp")]
        public async Task<IActionResult> SignUp(SignUpReq signUpReq)
        {
            if (!EMAIL_REGEX.IsMatch(signUpReq.Email))
            {
                return await BadWithLog("メールアドレスの形式が不正です。");
            }

            var ip = HttpContext.Features.Get<IHttpConnectionFeature>()?.LocalIpAddress?.ToString() ?? "";
            var isAuthenticated = await _context.Users.AnyAsync(
                item => item.Email == signUpReq.Email);

            // すでにメールアドレスが登録されている場合BadRequwstを返す。
            if (isAuthenticated)
            {
                return await BadWithLog("すでにメールアドレスが登録されています。");
            }

            byte[] hash = new byte[32];
            using (var sha256 = SHA256.Create())
            {
                hash = sha256.ComputeHash(Encoding.ASCII.GetBytes(signUpReq.Password));
            }

            var user = new User()
            {
                Id = Guid.NewGuid(),
                CreatedDate = DateTime.UtcNow,
                Name = signUpReq.Name,
                Email = signUpReq.Email,
                PasswordHash = Hash(signUpReq.Password),
            };

            var userInfo = new UserInfo()
            {
                UserId = user.Id,
            };

            var userCookie = new UserCookie()
            {
                UserId = user.Id,
                CookieId = Guid.NewGuid(),
                ExprirationDate = DateTime.Now.AddDays(7),
            };

            await _context.Users.AddAsync(user);
            await _context.UserInfos.AddAsync(userInfo);
            await _context.UserCookies.AddAsync(userCookie);
            await _context.SaveChangesAsync();
            return await OkWithLog(new UserInfoWithCookie() { UserInfo = userInfo, CookieId = userCookie.CookieId }, user.Id);
        }

        /// <summary>
        /// ログイン
        /// </summary>
        /// <param name="loginUserReq"></param>
        /// <returns></returns>
        [HttpPost("LogIn")]
        public async Task<IActionResult> LogIn(LoginReq loginUserReq)
        {
            if (!EMAIL_REGEX.IsMatch(loginUserReq.Email))
            {
                return await BadWithLog("メールアドレスの形式が不正です。");
            }

            byte[] hash = new byte[32];

            var user = await _context.Users.FirstOrDefaultAsync(item =>
                item.Email == loginUserReq.Email && item.PasswordHash == Hash(loginUserReq.Password));
            if (user == null)
            {
                return await BadWithLog("メールアドレスまたはパスワードが間違っています。");
            }

            var userCookie = await _context.UserCookies.FirstOrDefaultAsync(item => item.UserId == user.Id);

            if (userCookie == null)
            {
                userCookie = new UserCookie()
                {
                    UserId = user.Id,
                    CookieId = Guid.NewGuid(),
                    ExprirationDate = DateTime.Now.AddDays(7),
                };
                await _context.UserCookies.AddAsync(userCookie);
            }
            else
            {
                // 存在する場合CookieIdの更新
                userCookie.CookieId = Guid.NewGuid();
            }

            var userInfo = await _context.UserInfos.FirstOrDefaultAsync(item => item.UserId == user.Id);
            if (userInfo == null)
            {
                userInfo = new UserInfo()
                {
                    UserId = user.Id,
                };
            }

            await _context.SaveChangesAsync();
            return await OkWithLog(new UserInfoWithCookie() { UserInfo = userInfo, CookieId = userCookie.CookieId }, user.Id);
        }

        /// <summary>
        /// メールアドレスの入力をして送信したときに呼ばれるメソッド
        /// </summary>
        /// <param name="resetPasswordReq"></param>
        /// <returns></returns>
        [HttpPost("ResetPassword")]
        public async Task<IActionResult> ResetPassword(ResetPasswordReq resetPasswordReq)
        {
            var user = await _context.Users.FirstOrDefaultAsync(
                item => item.Email == resetPasswordReq.Email);

            if (user == null)
            {
                return await OkWithLog(new StatusResponce() { Status = StatusEnum.NotFound },
                    null);
            }

            ReissuePasswordUrl reissuePasswordUrl = new ReissuePasswordUrl()
            {
                OneTimeUrlId = Guid.NewGuid(),
                ExprirationDate = DateTime.Now.AddDays(1),
                UserId = user.Id,
            };

            var reissu = await _context.ReissuePasswordUrls
                .FirstOrDefaultAsync(item => reissuePasswordUrl.UserId == item.UserId);

            if (reissu != null)
            {
                reissu = reissuePasswordUrl;
            }
            else
            {
                await _context.AddAsync(reissuePasswordUrl);
            }

            try
            {
                SendNewPassword(user.Name, user.Email, reissuePasswordUrl.OneTimeUrlId);
            }
            catch
            {
                return await BadWithLog("Mail Error");
            }

            await _context.SaveChangesAsync();

            return await OkWithLog(new StatusResponce() { Status = StatusEnum.Ok }, user.Id);
        }

        /// <summary>
        /// 新しいパスワードを発行する画面を表示させるためのメソッド
        /// </summary>
        /// <returns></returns>
        [HttpGet("NewPassword/{id:guid}")]
        public async Task<IActionResult> NewPasswordSetting(Guid id)
        {
            var reissuePasswordUrl = _context.ReissuePasswordUrls.FirstOrDefault(
                item => item.OneTimeUrlId == id && item.ExprirationDate > DateTime.Now);
            if (reissuePasswordUrl == null)
            {
                return await BadWithLog("URLが有効ではありません。");
            }

            return await OkWithLog(new StatusResponce() { Status = StatusEnum.Ok }, reissuePasswordUrl.UserId);

        }

        [HttpPost("NewPassword")]
        public async Task<IActionResult> NewPasswordSetting(NewPasswordSettingReq newPasswordSettingReq)
        {
            // URLが有効であるか確認
            var reissuePasswordUrl = _context.ReissuePasswordUrls.FirstOrDefault(
                item => item.OneTimeUrlId == newPasswordSettingReq.UrlId
                && item.ExprirationDate > DateTime.Now);

            if (reissuePasswordUrl == null)
            {
                return await BadWithLog("URLが有効ではありません。");
            }
            // 有効な場合、ReissuePasswordUrlsからUser情報を取得してパスワードを変更する
            var reissue = await _context.ReissuePasswordUrls.FirstOrDefaultAsync(item => item.OneTimeUrlId == newPasswordSettingReq.UrlId);
            var user = await _context.Users.FirstOrDefaultAsync(item => item.Id == reissue!.UserId);

            user.PasswordHash = Hash(newPasswordSettingReq.Password);
            await _context.SaveChangesAsync();

            return await OkWithLog(new StatusResponce() { Status = StatusEnum.Ok }, user.Id);
        }

        [HttpPost("ResettingPassword")]
        public async Task<IActionResult> ResettingPassword(ResettingPasswordReq resettingPasswordReq)
        {
            var user = _context.Users.FirstOrDefault(
                item => item.Id == resettingPasswordReq.UserId
                && item.PasswordHash == Hash(resettingPasswordReq.OldPassword));

            if (user == null)
            {
                return await BadWithLog("パスワードが間違っています。");
            }

            user.PasswordHash = Hash(resettingPasswordReq.NewPassword);

            await _context.SaveChangesAsync();

            return await OkWithLog(new StatusResponce() { Status = StatusEnum.Ok }, user.Id);
        }

        private string GenerateRandomPassword()
        {
            Random random = new();
            StringBuilder code = new();
            char[] chars = new char[] {
                'a', 'b', 'c', 'd', 'e', 'f', 'g', 'h', 'i', 'j', 'k', 'l', 'm', 'n', 'o', 'p', 'q', 'r', 's', 't', 'u', 'v', 'w', 'x', 'y', 'z',
                'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J', 'K', 'L', 'M', 'N', 'O', 'P', 'Q', 'R', 'S', 'T', 'U', 'V', 'W', 'X', 'Y', 'Z',
                '0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '!', '?', '.'};

            for (int i = 0; i < 20; i++)
            {
                code.Append(random.Next(0, chars.Length));
            }
            return code.ToString();
        }

        private async void SendNewPassword(string userName, string email, Guid resetGuid)
        {
            var smtpHostName = "smtp.gmail.com";

            var smtpPort = 587;
            var smtpAuthUser = Env.GetString("SMTP_AUTH_USER");
            //var smtpAuthPassword = "myfwvcrjzrydauen";
            var smtpAuthPassword = Env.GetString("SMTP_AUTH_PASSWORD");

            // メールの内容
            var from = "yuta.k.prg@gmail.com";
            var to = email;

            var resetUrl = $"https://infgame.harx.site/api/ResetPassword/{resetGuid}";
            var subject = "< 認証コードの送信 > InfOtoge";
            var body = $"HELLO, {userName}!\n\n以下のURLからパスワードを変更してください。🦀\n\n{resetUrl}";
            var textFormat = TextFormat.Text;

            // MailKit におけるメールの情報
            var message = new MimeMessage();

            // 送り元情報  
            message.From.Add(MailboxAddress.Parse(from));

            // 宛先情報  
            message.To.Add(MailboxAddress.Parse(to));

            // 表題  
            message.Subject = subject;

            // 内容  
            var textPart = new TextPart(textFormat)
            {
                Text = body,
            };
            message.Body = textPart;

            using var client = new SmtpClient();

            // SMTPサーバに接続  
            await client.ConnectAsync(smtpHostName, smtpPort, SecureSocketOptions.Auto);

            if (string.IsNullOrEmpty(smtpAuthUser) == false)
            {
                // SMTPサーバ認証  
                await client.AuthenticateAsync(smtpAuthUser, smtpAuthPassword);
            }

            // 送信  
            await client.SendAsync(message);

            // 切断  
            await client.DisconnectAsync(true);
        }

        /*

        [HttpPost("CreateUser")]
        public async Task<IActionResult> CreateUser(CreateUserReq createUserReq)
        {
            var isAuthenticated = await _context.Users.AnyAsync(item => item.Email == createUserReq.Email && item.IsAuthenticated);
            var ip = HttpContext.Features.Get<IHttpConnectionFeature>()?.LocalIpAddress?.ToString() ?? "";
            if (isAuthenticated)
            {
                return await BadWithLog("Not authenticated");
            }

            // すでにメールアドレスが登録されていて、認証が済んでいない場合、レコードを削除する。
            var userInTable = await _context.Users
                .FirstOrDefaultAsync(item => item.Email == createUserReq.Email && !item.IsAuthenticated);
            if (userInTable != null)
            {
                _context.Remove(userInTable);
            }

            var user = new User()
            {
                Id = Guid.NewGuid(),
                CreatedDate = DateTime.UtcNow,
                Name = createUserReq.Name,
                Email = createUserReq.Email,
                PasswordHash = createUserReq.PasswordHash,
            };

            // AutheniticatedCodeがすでにある場合はアップデートする。
            var authCode = await _context.AuthenticatedCodes
                .FirstOrDefaultAsync(item => item.UserId == user.Id);
            AuthenticatedCode newAuthCode = new()
            {
                UserId = user.Id,
                Code = CreateAuthenticatedCode(),
                ExproarionDate = DateTime.UtcNow.AddMinutes(10),
            };

            // 2回目以降の場合元のレコードを削除
            if (authCode != null)
            {
                _context.AuthenticatedCodes.Remove(authCode);
            }

            await _context.AuthenticatedCodes.AddAsync(newAuthCode);
            await _context.Users.AddAsync(user);

            try
            {
                SendMail(user.Email, user.Name, newAuthCode.Code);
            }
            catch
            {
                return await BadWithLog("Mail Error");
            }


            await _context.SaveChangesAsync();

            var res = new CreateUserRes()
            {
                UserId = user.Id,
            };

            return await OkWithLog(res, user.Id);
        }

        [HttpPost("AuthCode")]
        public async Task<IActionResult> AuthAuthenicationRequest(AuthAuthenticatedCodeReq authAuthenticatedCodeReq)
        {
            var ip = HttpContext.Features.Get<IHttpConnectionFeature>()?.LocalIpAddress?.ToString() ?? "";
            var AuthAuthenticatedCode = await _context.AuthenticatedCodes.FirstOrDefaultAsync(item =>
                item.UserId == authAuthenticatedCodeReq.UserId
                && item.Code == authAuthenticatedCodeReq.Code
                && item.ExproarionDate > DateTime.UtcNow);
            if (AuthAuthenticatedCode != null)
            {
                var user = await _context.Users.FirstOrDefaultAsync(item => item.Id == authAuthenticatedCodeReq.UserId);
                user!.IsAuthenticated = true;

                var userCookie = new UserCookie()
                {
                    UserId = user!.Id,
                    CookieId = Guid.NewGuid(),
                    ExprirationDate = DateTime.UtcNow.AddDays(7),
                };

                await _context.UserCookies.AddAsync(userCookie);
                await _context.SaveChangesAsync();
                var res = new AuthAuthenticatedCodeRes()
                {
                    UserId = user!.Id,
                    CookieId = userCookie.CookieId

                };
                return await OkWithLog(res, authAuthenticatedCodeReq.UserId);
            }
            else
            {
                return await BadWithLog("AUTH CODE ERROR");
            }
        }

        [HttpPost("LogInB")]
        public async Task<IActionResult> LoginUser(LoginReq loginUserReq)
        {
            var ip = HttpContext.Features.Get<IHttpConnectionFeature>()?.LocalIpAddress?.ToString() ?? "";
            var user = await _context.Users.FirstOrDefaultAsync(item =>
                item.Email == loginUserReq.Email && item.PasswordHash == loginUserReq.PasswordHash
                && item.IsAuthenticated);

            if (user != null)
            {
                var cookie = await _context.UserCookies.FirstOrDefaultAsync(item =>
                    item.UserId == user.Id && item.ExprirationDate > DateTime.UtcNow);

                // Cookie情報がある場合、更新する
                if (cookie != null)
                {
                    cookie.ExprirationDate = DateTime.UtcNow.AddDays(7);
                }
                else
                {
                    cookie = new UserCookie()
                    {
                        UserId = user.Id,
                        CookieId = Guid.NewGuid(),
                        ExprirationDate = DateTime.UtcNow.AddDays(7),
                    };
                    _context.UserCookies.Add(cookie);

                }

                _context.SaveChanges();
                return await OkWithLog(cookie, user!.Id);
            }
            return await BadWithLog("User not found");
        }

        [HttpPost("CookieLogin")]
        public async Task<IActionResult> CookieLogin(CookieLoginReq cookieLoginReq)
        {
            var cookie = await _context.UserCookies.FirstOrDefaultAsync(item =>
                item.UserId == cookieLoginReq.UserId && item.CookieId == cookieLoginReq.CookieId
                && item.ExprirationDate > DateTime.UtcNow);

            if (cookie != null)
            {
                cookie.ExprirationDate = DateTime.UtcNow.AddDays(7);
                _context.SaveChanges();

                var user = await _context.Users.FirstOrDefaultAsync(user => user.Id == cookie.UserId);
                return await OkWithLog(cookie, user!.Id);
            }

            return await BadWithLog("Cookie is null");

        }

        [HttpPost("ReissuePassword")]
        public async Task<IActionResult> ReissuePassword(ReissuePasswordReq reissuePasswordReq)
        {
            var user = await _context.Users.FirstOrDefaultAsync(item => item.Email == reissuePasswordReq.Email);
            if (user != null)
            {
                var passwordUrl = new ReissuePasswordUrl()
                {
                    UserId = user.Id,
                    ExprirationDate = DateTime.UtcNow.AddMinutes(10),
                    OneTimeUrlId = Guid.NewGuid(),

                };
                SendMailReissuePassword(user.Email, passwordUrl.OneTimeUrlId.ToString());
                return Ok();
            }
            return BadRequest();
        }

        [HttpGet("ReissuePassword/{id}")]
        public async Task<IActionResult> ReissuePassword(string id)
        {
            var reisue = await _context.ReissuePasswordUrls
                .FirstOrDefaultAsync(item =>
                    item.OneTimeUrlId.ToString() == id && item.ExprirationDate > DateTime.UtcNow);
            if (reisue != null)
            {
                var user = await _context.Users.FindAsync(reisue.UserId);
                return Ok(new { user!.Email });
            }
            return BadRequest();
        }

        [HttpPost("NewPassword")]
        public async Task<IActionResult> NewPassword(NewPasswordReq newPasswordReq)
        {
            var user = await _context.Users.FindAsync(newPasswordReq.UserId);
            if (user != null)
            {
                if (user.PasswordHash == newPasswordReq.OldPassword)
                {
                    user.PasswordHash = newPasswordReq.NewPassword;
                    return Ok(new { user.Id });
                }
            }
            return BadRequest();
        }

        private static string CreateAuthenticatedCode()
        {
            Random random = new();
            StringBuilder code = new();
            for (int i = 0; i < 6; i++)
            {
                code.Append(random.Next(0, 9));
            }
            return code.ToString();

        }

        private static string CreateAuthenticatedCodeAdmin()
        {
            Random random = new();
            StringBuilder code = new();
            char[] chars = new char[] {
                'a', 'b', 'c', 'd', 'e', 'f', 'g', 'h', 'i', 'j', 'k', 'l', 'm', 'n', 'o', 'p', 'q', 'r', 's', 't', 'u', 'v', 'w', 'x', 'y', 'z',
                'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J', 'K', 'L', 'M', 'N', 'O', 'P', 'Q', 'R', 'S', 'T', 'U', 'V', 'W', 'X', 'Y', 'Z',
                '0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '!', '?', '$', '+', '-'};
            for (int i = 0; i < 300; i++)
            {
                code.Append(random.Next(0, chars.Length));
            }
            return code.ToString();
        }

        private static void SendMail(string email, string userName, string authCode)
        {
            var smtpHostName = "smtp.gmail.com";

            var smtpPort = 587;
            var smtpAuthUser = "yuta.k.prg";
            smtpAuthUser = Env.GetString("SMTP_AUTH_USER");
            //var smtpAuthPassword = "myfwvcrjzrydauen";
            var smtpAuthPassword = Environment.GetEnvironmentVariable("MAIL_PASSWORD", EnvironmentVariableTarget.Machine);
            smtpAuthPassword = "myfwvcrjzrydauen";
            smtpAuthPassword = Env.GetString("SMTP_AUTH_PASSWORD");

            // メールの内容
            var from = "yuta.k.prg@gmail.com";
            var to = email;

            var subject = "< 認証コードの送信 > InfOtoge";
            var body = $"HELLO, {userName}!\nInfGameで以下の認証コードを入力してください。🦀\n\n{authCode}";
            var textFormat = TextFormat.Text;

            // MailKit におけるメールの情報
            var message = new MimeMessage();

            // 送り元情報  
            message.From.Add(MailboxAddress.Parse(from));

            // 宛先情報  
            message.To.Add(MailboxAddress.Parse(to));

            // 表題  
            message.Subject = subject;

            // 内容  
            var textPart = new TextPart(textFormat)
            {
                Text = body,
            };
            message.Body = textPart;

            using var client = new SmtpClient();

            // SMTPサーバに接続  
            client.Connect(smtpHostName, smtpPort, SecureSocketOptions.Auto);

            if (string.IsNullOrEmpty(smtpAuthUser) == false)
            {
                // SMTPサーバ認証  
                client.Authenticate(smtpAuthUser, smtpAuthPassword);
            }

            // 送信  
            client.Send(message);

            // 切断  
            client.Disconnect(true);
        }

        private static void SendMailAdmin(string email, string authCode)
        {
            var smtpHostName = "smtp.gmail.com";
            var smtpPort = 587;
            var smtpAuthUser = "yuta.k.prg";
            //var smtpAuthPassword = "myfwvcrjzrydauen";
            var smtpAuthPassword = Environment.GetEnvironmentVariable("MAIL_PASSWORD");

            // メールの内容
            var from = "yuta.k.prg@gmail.com";
            var to = email;

            var subject = "< 認証コードの送信 > admin";
            var textFormat = TextFormat.Text;

            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(from));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            var textPart = new TextPart(textFormat)
            {
                Text = authCode,
            };
            message.Body = textPart;

            using var client = new SmtpClient();
            client.Connect(smtpHostName, smtpPort, SecureSocketOptions.Auto);

            if (string.IsNullOrEmpty(smtpAuthUser) == false)
            {
                client.Authenticate(smtpAuthUser, smtpAuthPassword);
            }

            client.Send(message);
            client.Disconnect(true);
        }

        private static void SendMailReissuePassword(string email, string url)
        {
            var smtpHostName = "smtp.gmail.com";
            var smtpPort = 587;
            var smtpAuthUser = "yuta.k.prg";
            //var smtpAuthPassword = "myfwvcrjzrydauen";
            var smtpAuthPassword = Environment.GetEnvironmentVariable("MAIL_PASSWORD");

            // メールの内容
            var from = "yuta.k.prg@gmail.com";
            var to = email;

            var subject = "パスワードの再設定";
            var textFormat = TextFormat.Text;

            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(from));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            var textPart = new TextPart(textFormat)
            {
                Text = url,
            };
            message.Body = textPart;

            using var client = new SmtpClient();
            client.Connect(smtpHostName, smtpPort, SecureSocketOptions.Auto);

            if (string.IsNullOrEmpty(smtpAuthUser) == false)
            {
                client.Authenticate(smtpAuthUser, smtpAuthPassword);
            }

            client.Send(message);
            client.Disconnect(true);
        }*/

        private async Task<IActionResult> OkWithLog(object? _object, Guid? userGuid)
        {
            if (userGuid == null)
            {
                userGuid = new("00000000000000000000000000000000");
            }
            var log = new AccessLog()
            {
                UserId = userGuid.Value,
                IpAddress = Ip,
            };
            await _context.AccessLogs.AddAsync(log);
            var ave = _context.AccessLogs
                //.OrderBy(item => item.AccessDate)
                .Take(10);
            //.AverageAsync(item => item.AccessDate.Ticks);
            int index = 0;
            long sum = 0;
            await ave.ForEachAsync((item) =>
            {
                sum += item.AccessDate.Ticks;

                if (index == ave.Count() - 1)
                {
                    // 平均値を出す
                    sum /= ave.Count();
                    //
                    sum -= item.AccessDate.Ticks;
                }
                index++;
            });

            var aveDate = sum;

            if (await _context.AccessAves
                .AnyAsync(item => item.UserId == userGuid && item.IpAddress == Ip))
            {
                var accessAve = await _context.AccessAves
                    .FirstAsync(item => item.UserId == userGuid && item.IpAddress == Ip);
                _context.AccessAves.Update(accessAve);
            }
            else
            {
                var accessAve = new AccessAve()
                {
                    UserId = userGuid.Value,
                    IpAddress = Ip,
                    Ave = aveDate
                };
                await _context.AccessAves.AddAsync(accessAve);
            }
            return Ok(_object);
        }

        private async Task<IActionResult> BadWithLog(string message)
        {
            var log = new AccessLog()
            {
                IsNoAcount = true,
                IpAddress = Ip
            };
            await _context.AccessLogs.AddAsync(log);
            return BadRequest(new { message });
        }

        private static string Hash(string targetText)
        {
            byte[] hashValue = new byte[32];
            using (var sha256 = SHA256.Create())
            {
                hashValue = sha256.ComputeHash(Encoding.ASCII.GetBytes(targetText));
            }
            string hashString = Encoding.ASCII.GetString(hashValue);
            return hashString;
        }
    }
}

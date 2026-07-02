using CourseService.DTOS;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace CourseService.Service
{
    public class EmailService:IEmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

      public async Task SendAssessmentResultEmail(string toEmail,StudentAssessmentResult result)
        {
            var host = _config["EmailSettings:Host"];
            var port = int.Parse(_config["EmailSettings:Port"]);
            var email = _config["EmailSettings:Email"];
            var password = _config["EmailSettings:Password"];

            string body = $@"
        <h2>Assessment Result</h2>

        <p><b>Assessment ID:</b> {result.AssessmentId}</p>
        <p><b>Student ID:</b> {result.StudentId}</p>

        <hr/>

        <p><b>MCQ Score:</b> {result.McqScore}/100</p>
        <p><b>Coding Score:</b> {result.CodingScore}/100</p>
        <p><b>Total Score:</b> {result.TotalScore}/200</p>

        <hr/>

        <h3>Analysis</h3>
        <p>{result.Analysis}</p>

        <h3>Strengths</h3>
        <p>{result.Strengths}</p>

        <h3>Weaknesses</h3>
        <p>{result.Weaknesses}</p>

        <h3>Recommendation</h3>
        <p>{result.Recommendation}</p>
        ";

            MailMessage mail = new MailMessage();

            mail.From = new MailAddress(email, $@"{result.Title}:- Assessment Result");
            mail.To.Add(toEmail);

            mail.Subject = $@"{result.Title}:- Assessment Result";
            mail.Body = body;
            mail.IsBodyHtml = true;

            SmtpClient smtp = new SmtpClient(host, port);

            smtp.EnableSsl = true;

            smtp.Credentials =
                new NetworkCredential(email, password);

            await smtp.SendMailAsync(mail);
        }


        public async Task SendInterviewResultEmail(
    string toEmail,
    InterviewSessionResult result)
        {
            var host = _config["EmailSettings:Host"];
            var port = int.Parse(_config["EmailSettings:Port"]);
            var email = _config["EmailSettings:Email"];
            var password = _config["EmailSettings:Password"];

            string strengths = "";

            foreach (var item in result.KeyStrengths)
            {
                strengths += $"<li>{item}</li>";
            }

            string weaknesses = "";

            foreach (var item in result.KeyWeaknesses)
            {
                weaknesses += $"<li>{item}</li>";
            }

            string body = $@"
    <html>

    <body style='font-family:Arial,sans-serif;'>

        <h2 style='color:#2E86C1;'>
            AI Mock Interview Result
        </h2>

        <hr/>

        <p><b>Role:</b> {result.Role}</p>

        <p><b>Total Questions:</b>
            {result.TotalQuestions}
        </p>

        <p><b>Answered Questions:</b>
            {result.AnsweredQuestions}
        </p>

        <p><b>Skipped Questions:</b>
            {result.SkippedQuestions}
        </p>

        <hr/>

        <p><b>Total Score:</b>
            {result.TotalScore}/{result.MaximumScore}
        </p>

        <p><b>Percentage:</b>
            {result.Percentage}%
        </p>

        <p><b>Average Score:</b>
            {result.AverageScore}/10
        </p>

        <hr/>

        <h3>Hiring Verdict</h3>

        <p>
            <b>{result.HiringVerdict}</b>
        </p>

        <h3>Overall Feedback</h3>

        <p>{result.OverallFeedback}</p>

        <h3>Strengths</h3>

        <ul>
            {strengths}
        </ul>

        <h3>Areas For Improvement</h3>

        <ul>
            {weaknesses}
        </ul>

        <h3>Recommendation</h3>

        <p>{result.Recommendation}</p>

        <hr/>

        <p>
            Thank you for using the AI Mock Interview Platform.
        </p>

    </body>

    </html>";

            MailMessage mail = new MailMessage();

            mail.From = new MailAddress(email, $"{result.Role}- AI Mock Interview Result ");

            mail.To.Add(toEmail);

            mail.Subject =
                $"AI Mock Interview Result - {result.Role}";

            mail.Body = body;

            mail.IsBodyHtml = true;

            SmtpClient smtp = new SmtpClient(host, port);

            smtp.EnableSsl = true;

            smtp.Credentials =
                new NetworkCredential(email, password);

            await smtp.SendMailAsync(mail);
        }



    }
}

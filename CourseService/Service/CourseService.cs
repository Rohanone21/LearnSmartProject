using CourseService.DTOS;
using CourseService.Models;
using CourseService.Repository;
using Microsoft.AspNetCore.Http.HttpResults;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;

namespace CourseService.Service
{
    public class CourseService : ICourseService
    {
        private readonly ICourseRepository _courseRepository;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _config;
        private readonly IStudentAssessmentRepository _resultRepo;
        private readonly IEmailService _emailService;
        public CourseService(
 ICourseRepository courseRepository,
 HttpClient httpClient,
 IConfiguration config,
 IStudentAssessmentRepository resultRepo,
 IEmailService emailService
 )
        {
            _courseRepository = courseRepository;

            _httpClient = httpClient;

            _config = config;

            _resultRepo = resultRepo;

            _emailService = emailService;

        }



        private CourseResponseDto MapToDto(Course course)
        {
            return new CourseResponseDto
            {
                CourseId = course.CourseId,
                Title = course.Title,
                Description = course.Description,
                Price = course.Price,
                Category = course.Category,
                CreatedBy = course.CreatedBy,
                IsApproved = course.IsApproved,
                Topic = course.Topic,
                Keywords = course.Keywords,
                Notes = course.Notes

            };
        }

        public async Task<CourseResponseDto> CreateCourse(CreateCourseDto dto, Guid tutorId)
        {
            // 🔥 Generate notes using AI
            var generatedNotes = await GenerateNotes(dto.Topic, dto.Keywords);

            var course = new Course
            {
                CourseId = 0,
                Title = dto.Title,
                Description = dto.Description,
                Price = dto.Price,
                Category = dto.Category,
                CreatedBy = tutorId,
                CreatedAt = DateTime.UtcNow,
                IsApproved = true,

                // ✅ ADD THESE (YOU MISSED)
                Topic = dto.Topic,
                Keywords = dto.Keywords,
                Notes = generatedNotes
            };

            var result = await _courseRepository.CreateAsync(course);
            return MapToDto(result);
        }


        public async Task<List<CourseResponseDto>> GetAllCourses()
        {
            var courses = await _courseRepository.GetAllAsync();
            return courses.Select(c => MapToDto(c)).ToList();
        }

        public async Task<CourseResponseDto> GetCourseById(int id)
        {
            var courses = await _courseRepository.GetByIdAsync(id);
            if (courses == null)
            {
                return null;
            }
            return MapToDto(courses);
        }
        public async Task<CourseResponseDto> UpdateCourse(int id, UpdateCourseDto dto, int tutorId)
        {
            var course = await _courseRepository.GetByIdAsync(id);

            if (course == null)
            {
                return null;

            }
            course.Title = dto.Title;
            course.Description = dto.Description;
            course.Price = dto.Price;
            course.Category = dto.Category;

            var updated = await _courseRepository.UpdateAsync(course);
            return MapToDto(updated);

        }
        public async Task<bool> DeleteCourse(int id, int tutorId)
        {
            var courses = await _courseRepository.GetByIdAsync(id);
            if (courses == null)
            {
                return false;
            }
            return await _courseRepository.DeleteAsync(id);
        }

        private async Task<string> GenerateNotes(string topic, string keywords)
        {
            var apiKey = _config["Groq:ApiKey"];

            if (string.IsNullOrEmpty(apiKey))
                throw new Exception("Groq API key is missing");

            var prompt = $"Generate detailed study notes  for topic: {topic}. Include examples. Keywords: {keywords}.Provide large Amount of contents it Should cover Entire Topic.provide 5 pages book like chapter content";

            var requestBody = new
            {
                model = "llama-3.1-8b-instant",
                messages = new[]
                {
            new { role = "user", content = prompt }
        }
            };

            var request = new HttpRequestMessage(HttpMethod.Post,
                "https://api.groq.com/openai/v1/chat/completions");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);

            request.Content = new StringContent(
                JsonConvert.SerializeObject(requestBody),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.SendAsync(request);

            var content = await response.Content.ReadAsStringAsync();

            // ✅ IMPORTANT DEBUG
            Console.WriteLine("Groq Response: " + content);

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Groq API Error: {content}");
            }

            dynamic result = JsonConvert.DeserializeObject(content);

            // ✅ SAFE NULL CHECK
            if (result?.choices == null || result.choices.Count == 0)
            {
                throw new Exception("Invalid response from Groq API");
            }

            return result.choices[0].message.content.ToString();
        }


        public async Task<List<QuizDto>> GenerateQuizFromNotes(string notes)
        {
            try
            {
                var apiKey = _config["Groq:ApiKey"];

                if (string.IsNullOrEmpty(apiKey))
                    return new List<QuizDto>();

                var prompt = $@"
Generate 10 MCQ questions from the following notes.

IMPORTANT:
Return ONLY valid JSON (no explanation, no text outside JSON).

Format:
[
  {{
    ""question"": ""..."",
    ""options"": [""A"", ""B"", ""C"", ""D""],
    ""correctAnswer"": ""...""
  }}
]

Notes:
{notes}
";

                var requestBody = new
                {
                    model = "llama-3.1-8b-instant",
                    messages = new[]
                    {
                new { role = "user", content = prompt }
            }
                };

                var request = new HttpRequestMessage(HttpMethod.Post,
                    "https://api.groq.com/openai/v1/chat/completions");

                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", apiKey);

                request.Content = new StringContent(
                    JsonConvert.SerializeObject(requestBody),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await _httpClient.SendAsync(request);
                var content = await response.Content.ReadAsStringAsync();

                dynamic result = JsonConvert.DeserializeObject(content);

                var quizText = result?.choices?[0]?.message?.content?.ToString();

                if (string.IsNullOrEmpty(quizText))
                    return new List<QuizDto>();

                // 🔥 Clean response (sometimes AI adds ```json)
                quizText = quizText.Replace("```json", "").Replace("```", "").Trim();

                var quizList = JsonConvert.DeserializeObject<List<QuizDto>>(quizText);

                return quizList ?? new List<QuizDto>();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return new List<QuizDto>();
            }
        }


        public async Task<string> AskDoubtFromCourse(string notes, string question)
        {
            try
            {
                var apiKey = _config["Groq:ApiKey"];

                if (string.IsNullOrEmpty(apiKey))
                    return "AI not configured";

                var prompt = $@"
You are an expert tutor.

Answer the student's question ONLY based on the given course notes.

If the answer is not present in notes, say:
""This topic is not covered in the course.""

-----------------------
COURSE NOTES:
{notes}
-----------------------

STUDENT QUESTION:
{question}

Provide clear, very short structured explanation with examples.
";

                var requestBody = new
                {
                    model = "llama-3.1-8b-instant",
                    messages = new[]
                    {
                new { role = "user", content = prompt }
            }
                };

                var request = new HttpRequestMessage(HttpMethod.Post,
                    "https://api.groq.com/openai/v1/chat/completions");

                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", apiKey);

                request.Content = new StringContent(
                    JsonConvert.SerializeObject(requestBody),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await _httpClient.SendAsync(request);
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                    return $"AI Error: {content}";

                dynamic result = JsonConvert.DeserializeObject(content);

                return result?.choices?[0]?.message?.content?.ToString()
                       ?? "No response from AI";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }


        public async Task<CodingProblemDto> GenerateCodingProblem(string topic)
        {
            var apiKey = _config["Groq:ApiKey"];

            var prompt = $@"
Generate a very very  easy coding problem for topic: {topic}

Return ONLY JSON:

{{
  ""title"": ""..."",
  ""problemStatement"": ""..."",
  ""inputFormat"": ""..."",
  ""outputFormat"": ""..."",
  ""constraints"": ""..."",
  ""sampleInputs"": [""...""],
  ""sampleOutputs"": [""...""]
}}
";

            var requestBody = new
            {
                model = "llama-3.1-8b-instant",
                messages = new[]
                {
            new { role = "user", content = prompt }
        }
            };

            var request = new HttpRequestMessage(HttpMethod.Post,
                "https://api.groq.com/openai/v1/chat/completions");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);

            request.Content = new StringContent(
                JsonConvert.SerializeObject(requestBody),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.SendAsync(request);
            var content = await response.Content.ReadAsStringAsync();

            dynamic result = JsonConvert.DeserializeObject(content);

            var json = result?.choices?[0]?.message?.content?.ToString();

            json = json.Replace("```json", "").Replace("```", "").Trim();

            return JsonConvert.DeserializeObject<CodingProblemDto>(json);
        }


        public async Task<CodeResultDto> EvaluateCode(
    string problem,
    string code,
    string language
)
        {
            try
            {
                var apiKey = _config["Groq:ApiKey"];

                if (string.IsNullOrEmpty(apiKey))
                {
                    return new CodeResultDto
                    {
                        Marks = 0,
                        IsCorrect = false,
                        Output = "",
                        ExpectedOutput = "",
                        Errors = new List<string>
                {
                    "Groq API key missing"
                },
                        Feedback = "AI configuration error"
                    };
                }

                var prompt = $@"
You are an online coding judge.

Problem:
{problem}

Language:
{language}

Student Code:
{code}

user also going to take input check according to that also please
IMPORTANT RULES:
- ONLY evaluate:
  1. Compilation correctness
  2. Logic correctness
  3. Expected output correctness

- Ignore:
  - coding style
  - optimization
  - memory suggestions
  - best practices
  - bits/stdc++.h
  - using namespace std

- Assume suitable sample input yourself
- Generate expected output
- Compare student output with expected output

STRICT RESPONSE RULES:
- Return ONLY VALID JSON
- No explanation
- No markdown
- No ```json
- errors MUST ALWAYS be ARRAY OF STRINGS


Return format:

{{
  ""marks"": 100,
  ""isCorrect"": true,
  ""output"": ""olleh"",
  ""expectedOutput"": ""olleh"",
  ""errors"": [],
  ""feedback"": ""Correct solution""
}}

OR

{{
  ""marks"": 40,
  ""isCorrect"": false,
  ""output"": ""hello"",
  ""expectedOutput"": ""olleh"",
  ""errors"": [""String was not reversed""],
  ""feedback"": ""Logic incorrect""
}}
";

                var requestBody = new
                {
                    model = "llama-3.1-8b-instant",
                    messages = new[]
                    {
                new
                {
                    role = "user",
                    content = prompt
                }
            }
                };

                var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    "https://api.groq.com/openai/v1/chat/completions"
                );

                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", apiKey);

                request.Content = new StringContent(
                    JsonConvert.SerializeObject(requestBody),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await _httpClient.SendAsync(request);

                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return new CodeResultDto
                    {
                        Marks = 0,
                        IsCorrect = false,
                        Output = "",
                        ExpectedOutput = "",
                        Errors = new List<string>
                {
                    $"Groq API Error: {content}"
                },
                        Feedback = "API request failed"
                    };
                }

                dynamic result = JsonConvert.DeserializeObject(content);

                var json =
                    result?.choices?[0]?.message?.content?.ToString();

                if (string.IsNullOrWhiteSpace(json))
                {
                    return new CodeResultDto
                    {
                        Marks = 0,
                        IsCorrect = false,
                        Output = "",
                        ExpectedOutput = "",
                        Errors = new List<string>
                {
                    "Empty AI response"
                },
                        Feedback = "No evaluation returned"
                    };
                }

                json = json
                    .Replace("```json", "")
                    .Replace("```", "")
                    .Trim();

                Console.WriteLine("========== AI RESPONSE ==========");
                Console.WriteLine(json);

                try
                {
                    var parsed =
                        JsonConvert.DeserializeObject<CodeResultDto>(json);

                    if (parsed == null)
                    {
                        return new CodeResultDto
                        {
                            Marks = 0,
                            IsCorrect = false,
                            Output = "",
                            ExpectedOutput = "",
                            Errors = new List<string>
                    {
                        "Failed to parse AI response"
                    },
                            Feedback = json
                        };
                    }

                    parsed.Errors ??= new List<string>();

                    parsed.Output ??= "";

                    parsed.ExpectedOutput ??= "";

                    parsed.Feedback ??= "";

                    return parsed;
                }
                catch (Exception parseEx)
                {
                    return new CodeResultDto
                    {
                        Marks = 0,
                        IsCorrect = false,
                        Output = "",
                        ExpectedOutput = "",
                        Errors = new List<string>
                {
                    "Invalid JSON returned by AI",
                    parseEx.Message
                },
                        Feedback = json
                    };
                }
            }
            catch (Exception ex)
            {
                return new CodeResultDto
                {
                    Marks = 0,
                    IsCorrect = false,
                    Output = "",
                    ExpectedOutput = "",
                    Errors = new List<string>
            {
                ex.Message
            },
                    Feedback = "Evaluation failed"
                };
            }
        }



        public async Task<StudyPlanDto> GenerateStudyPlan(string topic, int days)
        {
            var apiKey = _config["Groq:ApiKey"];

            var prompt = $@"
Create a {days}-day study plan for topic: {topic}

Return ONLY VALID JSON.

Format:

[
  {{
    ""dayNumber"": 1,
    ""title"": ""Introduction to topic""
  }},
  {{
    ""dayNumber"": 2,
    ""title"": ""Core concepts""
  }}
]
";

            var requestBody = new
            {
                model = "llama-3.1-8b-instant",
                messages = new[]
                {
            new { role = "user", content = prompt }
        }
            };

            var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.groq.com/openai/v1/chat/completions"
            );

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);

            request.Content = new StringContent(
                JsonConvert.SerializeObject(requestBody),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.SendAsync(request);

            var content = await response.Content.ReadAsStringAsync();

            dynamic result = JsonConvert.DeserializeObject(content);

            var json = result?.choices?[0]?.message?.content?.ToString();

            json = json
                .Replace("```json", "")
                .Replace("```", "")
                .Trim();

            var plan =
                JsonConvert.DeserializeObject<List<StudyPlanDayDto>>(json);

            return new StudyPlanDto
            {
                Days = plan ?? new List<StudyPlanDayDto>()
            };
        }


        public async Task<StudyDayNotesDto> GenerateDayNotes(
    string courseTopic,
    int dayNumber,
    string dayTitle
)
        {
            var apiKey = _config["Groq:ApiKey"];

            var prompt = $@"
Generate detailed study notes for:

Course Topic:
{courseTopic}

Study Plan Day:
Day {dayNumber} - {dayTitle}

IMPORTANT:
- Generate beginner friendly notes
- Include examples
- Include explanation
- Include key points
- Make notes structured
";

            var requestBody = new
            {
                model = "llama-3.1-8b-instant",
                messages = new[]
                {
            new { role = "user", content = prompt }
        }
            };

            var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.groq.com/openai/v1/chat/completions"
            );

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);

            request.Content = new StringContent(
                JsonConvert.SerializeObject(requestBody),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.SendAsync(request);

            var content = await response.Content.ReadAsStringAsync();

            dynamic result = JsonConvert.DeserializeObject(content);

            var notes =
                result?.choices?[0]?.message?.content?.ToString();

            return new StudyDayNotesDto
            {
                DayNumber = dayNumber,
                Title = dayTitle,
                Notes = notes ?? ""
            };
        }


        public async Task<List<StudyDayQuizDto>> GenerateStudyDayQuiz(
        int dayNumber,
        string dayTitle,
        string notes
    )
        {
            try
            {
                var apiKey = _config["Groq:ApiKey"];

                if (string.IsNullOrEmpty(apiKey))
                {
                    return new List<StudyDayQuizDto>();
                }

                // ✅ LIMIT NOTES SIZE
                if (!string.IsNullOrEmpty(notes) && notes.Length > 1500)
                {
                    notes = notes.Substring(0, 1000);
                }

                var prompt = $@"
Generate ONLY 5 MCQ quiz questions.

Topic:
Day {dayNumber} - {dayTitle}

Study Notes:
{notes}

STRICT RULES:
- Return ONLY VALID JSON
- No explanation
- No markdown
- No extra text
- options must contain exactly 4 items

FORMAT:

[
  {{
    ""question"": ""What is string?"",
    ""options"": [
      ""Collection of chars"",
      ""Integer"",
      ""Float"",
      ""Array only""
    ],
    ""correctAnswer"": ""Collection of chars""
  }}
]
";

                var requestBody = new
                {
                    model = "llama-3.1-8b-instant",
                    temperature = 0.2,
                    max_tokens = 1200,
                    messages = new[]
                    {
                new
                {
                    role = "user",
                    content = prompt
                }
            }
                };

                var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    "https://api.groq.com/openai/v1/chat/completions"
                );

                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", apiKey);

                request.Content = new StringContent(
                    JsonConvert.SerializeObject(requestBody),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await _httpClient.SendAsync(request);

                var content = await response.Content.ReadAsStringAsync();

                Console.WriteLine("===== GROQ RESPONSE =====");
                Console.WriteLine(content);

                if (!response.IsSuccessStatusCode)
                {
                    return new List<StudyDayQuizDto>();
                }

                dynamic result = JsonConvert.DeserializeObject(content);

                var json =
                    result?.choices?[0]?.message?.content?.ToString();

                if (string.IsNullOrWhiteSpace(json))
                {
                    return new List<StudyDayQuizDto>();
                }

                json = json
                    .Replace("```json", "")
                    .Replace("```", "")
                    .Trim();

                Console.WriteLine("===== CLEAN JSON =====");
                Console.WriteLine(json);

                var quiz =
                    JsonConvert.DeserializeObject<List<StudyDayQuizDto>>(json);

                return quiz ?? new List<StudyDayQuizDto>();
            }
            catch (Exception ex)
            {
                Console.WriteLine("QUIZ ERROR:");
                Console.WriteLine(ex.Message);

                return new List<StudyDayQuizDto>();
            }
        }

        public async Task<List<InterviewQuestionDto>>
        GenerateInterviewQuestions(
            string companyName,
            string topic,
            int numberOfQuestions
        )
        {
            try
            {
                var apiKey = _config["Groq:ApiKey"];

                if (string.IsNullOrEmpty(apiKey))
                {
                    return new List<InterviewQuestionDto>();
                }

                var prompt = $@"
Generate {numberOfQuestions} previous interview questions 
asked in {companyName} company for topic: {topic}.
Provide with Proper Codes also for better explaination

IMPORTANT:
- Include theoretical interview questions
- Include fresher level questions
- Include beginner to advanced questions
- Provide detailed  answers
- Group naturally from easy to hard
- Return ONLY VALID JSON
- No markdown
- No explanation
- Provide with Proper Codes also for better explaination


FORMAT:

[
  {{
    ""question"": ""What is OOP?"",
    ""answer"": ""OOP is Object Oriented Programming..."",
    ""difficulty"": ""Easy""
  }}
]
";

                var requestBody = new
                {
                    model = "llama-3.1-8b-instant",
                    messages = new[]
                    {
                new
                {
                    role = "user",
                    content = prompt
                }
            }
                };

                var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    "https://api.groq.com/openai/v1/chat/completions"
                );

                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", apiKey);

                request.Content = new StringContent(
                    JsonConvert.SerializeObject(requestBody),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await _httpClient.SendAsync(request);

                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine(content);
                    return new List<InterviewQuestionDto>();
                }

                dynamic result =
                    JsonConvert.DeserializeObject(content);

                var json =
                    result?.choices?[0]?.message?.content?.ToString();

                if (string.IsNullOrWhiteSpace(json))
                {
                    return new List<InterviewQuestionDto>();
                }

                json = json
                    .Replace("```json", "")
                    .Replace("```", "")
                    .Trim();

                var questions =
                    JsonConvert.DeserializeObject<List<InterviewQuestionDto>>(json);

                return questions ?? new List<InterviewQuestionDto>();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                return new List<InterviewQuestionDto>();
            }
        }



        public async Task<List<CompanyCodingQuestionDto>>
GenerateCompanyCodingQuestions(
    string companyName,
    string topic,
    int numberOfQuestions
)
        {
            try
            {
                var apiKey = _config["Groq:ApiKey"];

                var prompt = $@"
Generate {numberOfQuestions} EASY previous coding interview questions
asked in {companyName} for topic: {topic}.

IMPORTANT:
- Questions should be beginner friendly
- Include proper coding problem statement
- Include sample input/output
- Return ONLY VALID JSON
- No markdown
- No explanation

FORMAT:

[
  {{
    ""title"": ""Reverse String"",
    ""problemStatement"": ""Reverse given string"",
    ""inputFormat"": ""One string"",
    ""outputFormat"": ""Reversed string"",
    ""constraints"": ""1 <= length <= 100"",
    ""sampleInputs"": [""hello""],
    ""sampleOutputs"": [""olleh""]
  }}
]
";

                var requestBody = new
                {
                    model = "llama-3.1-8b-instant",
                    messages = new[]
                    {
                new
                {
                    role = "user",
                    content = prompt
                }
            }
                };

                var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    "https://api.groq.com/openai/v1/chat/completions"
                );

                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", apiKey);

                request.Content = new StringContent(
                    JsonConvert.SerializeObject(requestBody),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await _httpClient.SendAsync(request);

                var content = await response.Content.ReadAsStringAsync();

                dynamic result = JsonConvert.DeserializeObject(content);

                var json =
                    result?.choices?[0]?.message?.content?.ToString();

                json = json
                    .Replace("```json", "")
                    .Replace("```", "")
                    .Trim();

                var questions =
                    JsonConvert.DeserializeObject<List<CompanyCodingQuestionDto>>(json);

                return questions ?? new List<CompanyCodingQuestionDto>();
            }
            catch
            {
                return new List<CompanyCodingQuestionDto>();
            }
        }


        public async Task<StudyDayCodingDto>
  GenerateDayCodingQuestion(
      int dayNumber,
      string dayTitle
  )
        {
            try
            {
                var apiKey =
                _config["Groq:ApiKey"];

                var prompt = $@"

Generate EXACTLY ONE coding problem.

Day:
{dayNumber}

Topic:
{dayTitle}

STRICT RULES:

Return ONLY VALID JSON.

NO markdown.
NO explanation.

FORMAT:

{{
   ""title"": ""..."",

   ""problemStatement"": ""..."",

   ""inputFormat"": ""..."",

   ""outputFormat"": ""..."",

   ""constraints"": ""..."",

   ""sampleInputs"": [
      ""...""
   ],

   ""sampleOutputs"": [
      ""...""
   ]
}}
";

                var requestBody =
                new
                {
                    model =
                    "llama-3.1-8b-instant",

                    temperature = 0.2,

                    messages =
                    new[]
                    {
                new
                {
                    role="user",
                    content=prompt
                }
                    }
                };

                var request =
                new HttpRequestMessage(
                    HttpMethod.Post,
                    "https://api.groq.com/openai/v1/chat/completions"
                );

                request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    apiKey
                );

                request.Content =
                new StringContent(
                    JsonConvert.SerializeObject(
                        requestBody
                    ),
                    Encoding.UTF8,
                    "application/json"
                );

                var response =
                await _httpClient
                .SendAsync(request);

                var content =
                await response.Content
                .ReadAsStringAsync();

                dynamic result =
                JsonConvert
                .DeserializeObject(
                    content
                );

                var json =
                result?.choices?[0]?
                .message?
                .content?
                .ToString();

                json = json?
                .Replace(
                    "```json",
                    ""
                )
                .Replace(
                    "```",
                    ""
                )
                .Trim();

                Console.WriteLine(json);

                JToken token =
                JToken.Parse(
                    json
                );

                JObject obj;

                if (
                    token
                    is JArray arr
                )
                {
                    obj =
                    (JObject)
                    arr.First;
                }
                else
                {
                    obj =
                    (JObject)
                    token;
                }

                List<string>
                sampleInputs =
                new();

                List<string>
                sampleOutputs =
                new();

                if (
                    obj["sampleInputs"]
                    != null
                )
                {
                    foreach (
                        var item
                        in obj[
                        "sampleInputs"
                        ]
                    )
                    {
                        if (
                            item.Type ==
                            JTokenType.Array
                        )
                        {
                            sampleInputs
                            .AddRange(
                                item
                                .Values<string>()
                            );
                        }
                        else
                        {
                            sampleInputs
                            .Add(
                                item
                                .ToString()
                            );
                        }
                    }
                }

                if (
                    obj["sampleOutputs"]
                    != null
                )
                {
                    foreach (
                        var item
                        in obj[
                        "sampleOutputs"
                        ]
                    )
                    {
                        if (
                            item.Type ==
                            JTokenType.Array
                        )
                        {
                            sampleOutputs
                            .AddRange(
                                item
                                .Values<string>()
                            );
                        }
                        else
                        {
                            sampleOutputs
                            .Add(
                                item
                                .ToString()
                            );
                        }
                    }
                }

                return new
                StudyDayCodingDto
                {
                    Title =
                    obj["title"]?
                    .ToString()
                    ?? "",

                    ProblemStatement =
                    obj[
                    "problemStatement"
                    ]?
                    .ToString()
                    ?? "",

                    InputFormat =
                    obj[
                    "inputFormat"
                    ]?
                    .ToString()
                    ?? "",

                    OutputFormat =
                    obj[
                    "outputFormat"
                    ]?
                    .ToString()
                    ?? "",

                    Constraints =
                    obj[
                    "constraints"
                    ]?
                    .ToString()
                    ?? "",

                    SampleInputs =
                    sampleInputs,

                    SampleOutputs =
                    sampleOutputs
                };
            }
            catch (
                Exception ex
            )
            {
                return new
                StudyDayCodingDto
                {
                    Title =
                    "Parsing Error",

                    ProblemStatement =
                    ex.ToString(),

                    SampleInputs =
                    new List<string>(),

                    SampleOutputs =
                    new List<string>()
                };
            }
        }
        public async Task<Assessment> CreateAssessment(
CreateAssessmentDto dto,
Guid tutorId)
        {
            try
            {
                var apiKey =
                _config["Groq:ApiKey"];

                if (
                string.IsNullOrWhiteSpace(
                apiKey
                ))
                {
                    throw new Exception(
                    "Groq API key missing"
                    );
                }

                var prompt = $@"

Generate assessment.

Topic:
{dto.Topic}

Generate EXACTLY:

{dto.McqCount} MCQ

{dto.CodingCount} coding questions

STRICT RULES:

RETURN VALID JSON ONLY

NO markdown
NO explanation
NO code fences
NO ```cpp
NO extra text

MCQ MUST HAVE EXACTLY 4 OPTIONS

For solution use SINGLE LINE STRING.

Example:

""solution"":
""std::string reverseString(std::string s) {{ reverse(s.begin(),s.end()); return s; }}""

FORMAT:

{{
   ""mcqs"":[
      {{
         ""question"":"""",

         ""options"":[
            ""A"",
            ""B"",
            ""C"",
            ""D""
         ],

         ""correctAnswer"":""""
      }}
   ],

   ""coding"":[
      {{
         ""title"":"""",

         ""problemStatement"":"""",

         ""inputFormat"":"""",

         ""outputFormat"":"""",

         ""constraints"":"""",

         ""sampleInputs"":[
            """"
         ],

         ""sampleOutputs"":[
            """"
         ],

         ""solution"":""""
      }}
   ]
}}

";

                var body =
                new
                {
                    model =
                    "llama-3.1-8b-instant",

                    temperature = 0,

                    response_format =
                    new
                    {
                        type =
                        "json_object"
                    },

                    messages =
                    new[]
                    {
                new
                {
                    role =
                    "user",

                    content =
                    prompt
                }
                    }
                };

                var request =
                new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.groq.com/openai/v1/chat/completions"
                );

                request.Headers.Authorization =
                new AuthenticationHeaderValue(
                "Bearer",
                apiKey
                );

                request.Content =
                new StringContent(
                JsonConvert.SerializeObject(
                body
                ),
                Encoding.UTF8,
                "application/json"
                );

                var response =
                await _httpClient
                .SendAsync(
                request
                );

                var content =
                await response.Content
                .ReadAsStringAsync();

                Console.WriteLine(
                "RAW RESPONSE"
                );

                Console.WriteLine(
                content
                );

                if (
                !response
                .IsSuccessStatusCode
                )
                {
                    throw new Exception(
                    content
                    );
                }

                dynamic result =
                JsonConvert
                .DeserializeObject(
                content
                );

                string json =
                result?
                .choices?[0]?
                .message?
                .content?
                .ToString()
                ?? "";

                if (
                string
                .IsNullOrWhiteSpace(
                json
                ))
                {
                    throw new Exception(
                    "Empty AI response"
                    );
                }

                json =
                json.Replace(
                "```json",
                ""
                )
                .Replace(
                "```cpp",
                ""
                )
                .Replace(
                "```",
                ""
                )
                .Replace(
                "\r",
                ""
                )
                .Trim();

                Console.WriteLine(
                "CLEAN JSON"
                );

                Console.WriteLine(
                json
                );

                JObject parsed;

                try
                {
                    parsed =
                    JObject.Parse(
                    json
                    );
                }
                catch
                {
                    int start =
                    json.IndexOf('{');

                    int end =
                    json.LastIndexOf(
                    '}'
                    );

                    if (
                    start >= 0
                    &&
                    end > start
                    )
                    {
                        json =
                        json.Substring(
                        start,
                        end -
                        start + 1
                        );
                    }

                    parsed =
                    JObject.Parse(
                    json
                    );
                }

                Assessment assessment =
                new Assessment
                {
                    Topic =
                    dto.Topic,

                    TutorId =
                    tutorId,

                    CreatedAt =
                    DateTime.UtcNow,

                    Mcqs =
                    new List<
                    AssessmentMcq>(),

                    CodingQuestions =
                    new List<
                    AssessmentCoding>()
                };

                foreach (
                var mcq
                in
                parsed["mcqs"]
                ??
                new JArray()
                )
                {
                    var options =
                    mcq["options"]?
                    .ToObject<
                    List<string>>()
                    ??
                    new List<string>();

                    assessment
                    .Mcqs
                    .Add(
                    new AssessmentMcq
                    {
                        Question =
                        mcq["question"]?
                        .ToString()
                        ?? "",

                        OptionA =
                        options
                        .ElementAtOrDefault(
                        0
                        )
                        ?? "",

                        OptionB =
                        options
                        .ElementAtOrDefault(
                        1
                        )
                        ?? "",

                        OptionC =
                        options
                        .ElementAtOrDefault(
                        2
                        )
                        ?? "",

                        OptionD =
                        options
                        .ElementAtOrDefault(
                        3
                        )
                        ?? "",

                        CorrectAnswer =
                        mcq[
                        "correctAnswer"
                        ]?
                        .ToString()
                        ?? ""
                    });
                }

                foreach (
                var coding
                in
                parsed["coding"]
                ??
                new JArray()
                )
                {
                    assessment
                    .CodingQuestions
                    .Add(
                    new AssessmentCoding
                    {
                        Title =
                        coding[
                        "title"
                        ]?
                        .ToString()
                        ?? "",

                        ProblemStatement =
                        coding[
                        "problemStatement"
                        ]?
                        .ToString()
                        ?? "",

                        InputFormat =
                        coding[
                        "inputFormat"
                        ]?
                        .ToString()
                        ?? "",

                        OutputFormat =
                        coding[
                        "outputFormat"
                        ]?
                        .ToString()
                        ?? "",

                        Constraints =
                        coding[
                        "constraints"
                        ]?
                        .ToString()
                        ?? "",

                        Solution =
                        coding[
                        "solution"
                        ]?
                        .ToString()
                        ?? "",

                        SampleInputs =
                        coding[
                        "sampleInputs"
                        ]?
                        .ToObject<
                        List<string>>()
                        ??
                        new List<
                        string>(),

                        SampleOutputs =
                        coding[
                        "sampleOutputs"
                        ]?
                        .ToObject<
                        List<string>>()
                        ??
                        new List<
                        string>()
                    });
                }

                return assessment;
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                ex.ToString()
                );

                throw;
            }
        }
        public async Task<StudentAssessmentResult>
SubmitAssessment(SubmitAssessmentDto dto)
        {
            try
            {
                int mcqScore = 0;
                int codingScore = 0;

                //---------------------------------
                // MCQ CHECK
                //---------------------------------

                int mcqMarksPerQuestion =
                    dto.Mcqs.Count > 0
                    ? 100 / dto.Mcqs.Count
                    : 0;

                foreach (var mcq in dto.Mcqs)
                {
                    if (!string.IsNullOrWhiteSpace(mcq.Answer) &&
                        !string.IsNullOrWhiteSpace(mcq.CorrectAnswer) &&
                        mcq.Answer.Trim().ToUpper() ==
                        mcq.CorrectAnswer.Trim().ToUpper())
                    {
                        mcqScore += mcqMarksPerQuestion;
                    }
                }

                //---------------------------------
                // CODING CHECK
                //---------------------------------

                int codingTotal = 0;

                foreach (var c in dto.Coding)
                {
                    var result = await EvaluateCode(
                        c.Problem,
                        c.Code,
                        c.Language);

                    codingTotal += result.Marks;
                }

                codingScore =
                    dto.Coding.Count > 0
                    ? codingTotal / dto.Coding.Count
                    : 0;

                //---------------------------------
                // AI ANALYSIS
                //---------------------------------

                string analysisText = "Analysis unavailable";
                string strengths = "N/A";
                string weaknesses = "N/A";
                string recommendation = "N/A";

                var apiKey = _config["Groq:ApiKey"];

                if (!string.IsNullOrWhiteSpace(apiKey))
                {
                    var prompt = $@"
Student completed assessment.

MCQ Score: {mcqScore}/100

Coding Score: {codingScore}/100

Total Score: {mcqScore + codingScore}/200

Provide feedback.

RETURN ONLY JSON

{{
   ""analysis"": ""..."",
   ""strengths"": [""...""],
   ""weaknesses"": [""...""],
   ""recommendation"": ""...""
}}";

                    var body = new
                    {
                        model = "llama-3.1-8b-instant",
                        temperature = 0.3,
                        response_format = new
                        {
                            type = "json_object"
                        },
                        messages = new[]
                        {
                    new
                    {
                        role = "user",
                        content = prompt
                    }
                }
                    };

                    var request = new HttpRequestMessage(
                        HttpMethod.Post,
                        "https://api.groq.com/openai/v1/chat/completions");

                    request.Headers.Authorization =
                        new AuthenticationHeaderValue(
                            "Bearer",
                            apiKey);

                    request.Content =
                        new StringContent(
                            JsonConvert.SerializeObject(body),
                            Encoding.UTF8,
                            "application/json");

                    var response =
                        await _httpClient.SendAsync(request);

                    var content =
                        await response.Content.ReadAsStringAsync();

                    dynamic result =
                        JsonConvert.DeserializeObject(content);

                    string json =
                        result?.choices?[0]?.message?.content?.ToString()
                        ?? "{}";

                    json = json
                        .Replace("```json", "")
                        .Replace("```", "")
                        .Trim();

                    JObject ai = JObject.Parse(json);

                    analysisText =
                        ai["analysis"]?.ToString()
                        ?? analysisText;

                    strengths =
                        ai["strengths"]?.ToString()
                        ?? strengths;

                    weaknesses =
                        ai["weaknesses"]?.ToString()
                        ?? weaknesses;

                    recommendation =
                        ai["recommendation"]?.ToString()
                        ?? recommendation;
                }

                //---------------------------------
                // SAVE RESULT
                //---------------------------------

                var saveResult =
                    new StudentAssessmentSubmission
                    {
                        AssessmentId = dto.AssessmentId,
                        StudentId = dto.StudentId,
                        Title = dto.Title,
                        TutorId = dto.TutorId,
                        McqScore = mcqScore,
                        CodingScore = codingScore,
                        TotalScore = mcqScore + codingScore,
                        Analysis = analysisText,
                        Strengths = strengths,
                        Weaknesses = weaknesses,
                        Recommendation = recommendation,
                        SubmittedAt = DateTime.UtcNow,
                      
                    };

                Console.WriteLine("Tutor ID: " + dto.TutorId);

                await _resultRepo.AddResult(saveResult);

                //---------------------------------
                // RETURN RESULT
                //---------------------------------

                var finalResult =
                    new StudentAssessmentResult
                    {
                        AssessmentId = dto.AssessmentId,
                        StudentId = dto.StudentId,
                        Title = dto.Title,
                        TutorId = dto.TutorId,
                        McqScore = mcqScore,
                        CodingScore = codingScore,
                        TotalScore = mcqScore + codingScore,
                        Analysis = analysisText,
                        Strengths = strengths,
                        Weaknesses = weaknesses,
                        Recommendation = recommendation
                      
                    };

                //---------------------------------
                // SEND EMAIL
                //---------------------------------

  

                if (!string.IsNullOrWhiteSpace(dto.Email))
                {
                    await _emailService.SendAssessmentResultEmail(
                        dto.Email,
                        finalResult
                    );
                }

                return finalResult;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }


        public async Task<List<TutorAssessmentResultDto>>
GetTutorAssessmentResults(Guid tutorId)
        {
            var results =
                await _resultRepo.GetTutorResults("3fa85f64-5717-4562-b3fc-2c963f66afa6");

            return results
                .Select(x => new TutorAssessmentResultDto
                {
                    StudentId = x.StudentId,
                    AssessmentId = x.AssessmentId,
                    TotalScore = x.TotalScore,
                    McqScore = x.McqScore,
                    CodingScore = x.CodingScore,
                    Analysis = x.Analysis,
                    SubmittedAt = x.SubmittedAt
                })
                .ToList();
        }
        public async Task<QuestionBankDto> GenerateQuestionBank(string topic)
        {
            try
            {
                var apiKey = _config["Groq:ApiKey"];

                if (string.IsNullOrWhiteSpace(apiKey))
                    throw new Exception("Groq API Key not configured.");

                var prompt = $@"
Generate:

5 Interview/Theory Questions with detailed answers

2 Coding Questions with solutions

Topic:
{topic}

IMPORTANT:
- Return ONLY VALID JSON
- No markdown
- No explanation
- No extra text

FORMAT:

{{
  ""theoryQuestions"": [
    {{
      ""question"": ""What is C++?"",
      ""answer"": ""C++ is an object-oriented programming language...""
    }}
  ],
  ""codingQuestions"": [
    {{
      ""title"": ""Reverse String"",
      ""problemStatement"": ""Reverse a given string."",
      ""solution"": ""Use reverse() function or two-pointer technique.""
    }}
  ]
}}
";

                var requestBody = new
                {
                    model = "llama-3.1-8b-instant",
                    temperature = 0.2,
                    max_tokens =10000,
                    response_format = new
                    {
                        type = "json_object"
                    },
                    messages = new[]
                    {
                new
                {
                    role = "user",
                    content = prompt
                }
            }
                };

                var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    "https://api.groq.com/openai/v1/chat/completions"
                );

                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", apiKey);

                request.Content = new StringContent(
                    JsonConvert.SerializeObject(requestBody),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await _httpClient.SendAsync(request);

                var content = await response.Content.ReadAsStringAsync();

                Console.WriteLine("========== RAW GROQ RESPONSE ==========");
                Console.WriteLine(content);

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception(content);
                }

                dynamic result =
                    JsonConvert.DeserializeObject(content);

                string json =
                    result?.choices?[0]?.message?.content?.ToString()
                    ?? "";

                if (string.IsNullOrWhiteSpace(json))
                {
                    throw new Exception("Empty AI response");
                }

                json = json
                    .Replace("```json", "")
                    .Replace("```", "")
                    .Trim();

                Console.WriteLine("========== CLEAN JSON ==========");
                Console.WriteLine(json);

                JObject obj;

                try
                {
                    obj = JObject.Parse(json);
                }
                catch
                {
                    int start = json.IndexOf('{');
                    int end = json.LastIndexOf('}');

                    if (start >= 0 && end > start)
                    {
                        json = json.Substring(start, end - start + 1);
                    }

                    obj = JObject.Parse(json);
                }

                var bank = new QuestionBankDto
                {
                    Topic = topic,

                    TheoryQuestions =
                        obj["theoryQuestions"]?
                        .ToObject<List<TheoryQuestionDto>>()
                        ?? new List<TheoryQuestionDto>(),

                    CodingQuestions =
                        obj["codingQuestions"]?
                        .ToObject<List<CodingQuestionDto>>()
                        ?? new List<CodingQuestionDto>()
                };

                Console.WriteLine(
                    $"Theory Questions: {bank.TheoryQuestions.Count}");

                Console.WriteLine(
                    $"Coding Questions: {bank.CodingQuestions.Count}");

                return bank;
            }
            catch (Exception ex)
            {
                Console.WriteLine("QUESTION BANK ERROR:");
                Console.WriteLine(ex.ToString());

                return new QuestionBankDto
                {
                    Topic = topic,
                    TheoryQuestions = new List<TheoryQuestionDto>(),
                    CodingQuestions = new List<CodingQuestionDto>()
                };
            }
        }

        public async Task SendEmail(
  string toEmail,
  string subject,
  string body)
        {
            var host = _config["EmailSettings:Host"];
            var port = int.Parse(_config["EmailSettings:Port"]);
            var senderEmail = _config["EmailSettings:Email"];
            var password = _config["EmailSettings:Password"];

            using MailMessage mail = new MailMessage();

            mail.From = new MailAddress(senderEmail);
            mail.To.Add(toEmail);
            mail.Subject = subject;
            mail.Body = body;

            using SmtpClient smtp =
                new SmtpClient(host, port);

            smtp.EnableSsl = true;

            smtp.Credentials =
                new NetworkCredential(
                    senderEmail,
                    password
                );

            await smtp.SendMailAsync(mail);
        }

        public async Task SendQuestionBankEmail(
    string email,
    QuestionBankDto bank)
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine($"Topic : {bank?.Topic ?? "N/A"}");
            sb.AppendLine();
            sb.AppendLine("========== TOP 50 QUESTIONS ==========");
            sb.AppendLine();

            if (bank?.TheoryQuestions != null && bank.TheoryQuestions.Any())
            {
                foreach (var q in bank.TheoryQuestions)
                {
                    sb.AppendLine($"Q: {q.Question}");
                    sb.AppendLine($"Ans: {q.Answer}");
                    sb.AppendLine();
                }
            }
            else
            {
                sb.AppendLine("No theory questions available.");
                sb.AppendLine();
            }

            sb.AppendLine();
            sb.AppendLine("========== TOP 10 CODING QUESTIONS ==========");
            sb.AppendLine();

            if (bank?.CodingQuestions != null && bank.CodingQuestions.Any())
            {
                foreach (var c in bank.CodingQuestions)
                {
                    sb.AppendLine($"Title: {c.Title}");
                    sb.AppendLine($"Problem: {c.ProblemStatement}");
                    sb.AppendLine($"Solution: {c.Solution}");
                    sb.AppendLine();
                }
            }
            else
            {
                sb.AppendLine("No coding questions available.");
                sb.AppendLine();
            }

            await SendEmail(
                email,
                $"Question Bank - {bank?.Topic}",
                sb.ToString()
            );
        }


        public async Task<List<InterviewQuestionsDto>> GenerateInterviewQuestion(
            string topic,
            string role,
            string company,
            int numberOfQuestions)
        {
            var apiKey = _config["Groq:ApiKey"];

            var prompt = $@"
You are an experienced technical interviewer.
Provide only theoritical technical  Question do not include coding question here
Topic:
{topic}

Role:
{role}

Company:
{company}

Generate exactly {numberOfQuestions} interview questions.

Return ONLY JSON in this format:

{{
  ""questions"": [
    ""Question 1"",
    ""Question 2"",
    ""Question 3""
  ]
}}
";

            var body = new
            {
                model = "llama-3.1-8b-instant",
                response_format = new
                {
                    type = "json_object"
                },
                messages = new[]
                {
            new
            {
                role = "user",
                content = prompt
            }
        }
            };

            var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.groq.com/openai/v1/chat/completions"
            );

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    apiKey
                );

            request.Content =
                new StringContent(
                    JsonConvert.SerializeObject(body),
                    Encoding.UTF8,
                    "application/json"
                );

            var response =
                await _httpClient.SendAsync(request);

            response.EnsureSuccessStatusCode();

            var content =
                await response.Content.ReadAsStringAsync();

            dynamic result =
                JsonConvert.DeserializeObject(content);

            string json =
                result?.choices?[0]?.message?.content?.ToString()
                ?? "{}";

            json = json
                .Replace("```json", "")
                .Replace("```", "")
                .Trim();

            JObject obj = JObject.Parse(json);

            var questionsArray =
                obj["questions"] as JArray;

            var questions =
                new List<InterviewQuestionsDto>();

            if (questionsArray != null)
            {
                int count = 1;

                foreach (var q in questionsArray)
                {
                    questions.Add(
                        new InterviewQuestionsDto
                        {
                            QuestionNumber = count++,
                            Question = q?.ToString() ?? ""
                        });
                }
            }

            return questions;
        }

        private bool IsInvalidAnswer(string answer)
        {
            if (string.IsNullOrWhiteSpace(answer))
                return true;

            answer = answer.Trim();

            if (answer.Length < 15)
                return true;

            return false;
        }

        private bool IsGarbage(string answer)
        {
            if (string.IsNullOrWhiteSpace(answer))
                return true;

            answer = answer.Trim();

            // very short
            if (answer.Length < 5)
                return true;

            // only random letters without spaces
            if (Regex.IsMatch(answer, @"^[a-zA-Z]{1,10}$"))
                return true;

            // repeated characters
            if (Regex.IsMatch(answer, @"^(.)\1{4,}$"))
                return true;

            return false;
        }


        public async Task<InterviewEvaluationDto>
EvaluateInterviewAnswer(
InterviewAnswerDto dto)
        {

            if (IsGarbage(dto.Answer))
            {
                return new InterviewEvaluationDto
                {
                    Score = 0,
                    Feedback = "Answer is invalid or irrelevant.",
                    Strengths = new List<string>(),
                    Weaknesses = new List<string>
        {
            "No meaningful technical explanation provided."
        },
                    SuggestedAnswer =
                        "Please provide a relevant technical explanation."
                };
            }

            var apiKey =
                _config["Groq:ApiKey"];

            var prompt = $@"
You are an expert senior software engineer conducting a technical interview.

Role:
{dto.Role}

Interview Question:
{dto.Question}

Candidate Answer:
{dto.Answer}

Evaluation Instructions:

1. Evaluate ONLY the candidate answer.
2. First determine whether the answer is relevant to the question.

IRRELEVANT ANSWERS:
- Random letters (asdfgh, xyz, qwerty)
- Nonsense text
- Completely unrelated answers
- Empty answers

Only in these cases assign score between 0 and 2.

SHORT ANSWERS:
If the answer is short but technically correct, DO NOT assign zero.
Instead:
- Basic but correct answer → 4 to 6
- Good answer with some missing details → 6 to 8
- Detailed and complete answer → 8 to 10

Important:
- Never classify technically correct content as random text.
- If the answer correctly explains major concepts, give credit.
- Reward partial understanding.
- Penalize only factual mistakes or missing details.
- Do not expect perfect textbook definitions.

Scoring Rubric:

0 = Empty, nonsense, or irrelevant answer
1-2 = Very poor answer
3-4 = Limited understanding
5-6 = Basic understanding
7-8 = Good understanding with minor gaps
9-10 = Excellent, complete, and accurate

Return ONLY valid JSON.

{{
  ""score"": 0,
  ""feedback"": """",
  ""strengths"": [],
  ""weaknesses"": [],
  ""suggestedAnswer"": """"
}}
";

            var body = new
            {
                model = "llama-3.1-8b-instant",

                response_format = new
                {
                    type = "json_object"
                },

                messages = new[]
                {
            new
            {
                role = "user",
                content = prompt
            }
        }
            };

            var request =
                new HttpRequestMessage(
                    HttpMethod.Post,
                    "https://api.groq.com/openai/v1/chat/completions"
                );

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    apiKey
                );

            request.Content =
                new StringContent(
                    JsonConvert.SerializeObject(body),
                    Encoding.UTF8,
                    "application/json"
                );

            var response =
                await _httpClient.SendAsync(request);

            var content =
                await response.Content.ReadAsStringAsync();

            dynamic result =
                JsonConvert.DeserializeObject(content);

            string json =
                result?.choices?[0]?.message?.content?.ToString()
                ?? "{}";

            return JsonConvert.DeserializeObject<InterviewEvaluationDto>(
                json
            );
        }

        public async Task<InterviewSessionResult>
     GenerateFinalInterviewResult(
     string role,
     int totalQuestions,
     List<InterviewEvaluationDto> results)
        {
            int answeredQuestions = results.Count;

            int skippedQuestions =
                totalQuestions - answeredQuestions;

            int totalScore =
                results.Sum(x => x.Score);

            int maximumScore =
                totalQuestions * 10;

            double percentage =
                maximumScore == 0
                ? 0
                : ((double)totalScore / maximumScore) * 100;

            double averageScore =
                answeredQuestions == 0
                ? 0
                : results.Average(x => x.Score);

            var strengths =
                results
                .SelectMany(x => x.Strengths)
                .GroupBy(x => x)
                .OrderByDescending(x => x.Count())
                .Take(5)
                .Select(x => x.Key)
                .ToList();

            var weaknesses =
                results
                .SelectMany(x => x.Weaknesses)
                .GroupBy(x => x)
                .OrderByDescending(x => x.Count())
                .Take(5)
                .Select(x => x.Key)
                .ToList();

            string recommendation;
            string verdict;

            if (percentage >= 85)
            {
                recommendation =
                    "Excellent performance. Ready for technical interviews.";

                verdict =
                    "Strong Hire";
            }
            else if (percentage >= 70)
            {
                recommendation =
                    "Good performance. Minor improvements recommended.";

                verdict =
                    "Hire";
            }
            else if (percentage >= 50)
            {
                recommendation =
                    "Needs more practice before interviews.";

                verdict =
                    "Borderline";
            }
            else
            {
                recommendation =
                    "Requires significant preparation.";

                verdict =
                    "Not Ready";
            }

            return new InterviewSessionResult
            {
                Role = role,

                TotalQuestions = totalQuestions,

                AnsweredQuestions = answeredQuestions,

                SkippedQuestions = skippedQuestions,

                TotalScore = totalScore,

                MaximumScore = maximumScore,

                Percentage = Math.Round(percentage, 2),

                AverageScore = Math.Round(averageScore, 2),

                KeyStrengths = strengths,

                KeyWeaknesses = weaknesses,

                OverallFeedback =
                    $"You answered {answeredQuestions} out of {totalQuestions} questions. Your overall score is {totalScore}/{maximumScore} with a percentage of {Math.Round(percentage, 2)}%.",

                Recommendation = recommendation,

                HiringVerdict = verdict
            };
        }

        public async Task<NotesSummaryDto>
GenerateNotesSummary(string notes)
        {
            try
            {
                var apiKey = _config["Groq:ApiKey"];

                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    throw new Exception("Groq API Key Missing");
                }

                // Prevent huge payload
                if (notes.Length > 5000)
                {
                    notes = notes.Substring(0, 5000);
                }

                var prompt = $@"

You are an expert teacher.

Analyze the following study notes.

Generate:

1. Short Summary
2. Important Points
3. Keywords for Revision

STRICT RULES:

Return ONLY VALID JSON.

NO markdown.
NO explanation.
NO extra text.

FORMAT:

{{
   ""summary"": ""Short summary here"",

   ""importantPoints"": [
      ""Point 1"",
      ""Point 2"",
      ""Point 3""
   ],

   ""keywords"": [
      ""Keyword1"",
      ""Keyword2"",
      ""Keyword3""
   ]
}}

NOTES:

{notes}

";

                var body = new
                {
                    model = "llama-3.1-8b-instant",

                    temperature = 0.3,

                    response_format = new
                    {
                        type = "json_object"
                    },

                    messages = new[]
                    {
                new
                {
                    role = "user",
                    content = prompt
                }
            }
                };

                var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    "https://api.groq.com/openai/v1/chat/completions"
                );

                request.Headers.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        apiKey
                    );

                request.Content =
                    new StringContent(
                        JsonConvert.SerializeObject(body),
                        Encoding.UTF8,
                        "application/json"
                    );

                var response =
                    await _httpClient.SendAsync(request);

                var content =
                    await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception(content);
                }

                dynamic result =
                    JsonConvert.DeserializeObject(content);

                string json =
                    result?.choices?[0]?.message?.content?.ToString()
                    ?? "{}";

                json = json
                    .Replace("```json", "")
                    .Replace("```", "")
                    .Trim();

                Console.WriteLine(json);

                var summary =
                    JsonConvert.DeserializeObject<NotesSummaryDto>(json);

                return summary ?? new NotesSummaryDto();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());

                return new NotesSummaryDto
                {
                    Summary = "Unable to generate summary",

                    ImportantPoints = new List<string>
            {
                ex.Message
            },

                    Keywords = new List<string>()
                };
            }
        }

        public async Task<RevisionResponseDto> GenerateRevision(string notes)
        {
            var apiKey = _config["Groq:ApiKey"];

            var prompt = $@"

You are an expert DSA Tutor.

Generate COMPLETE REVISION PACKAGE.

Course Notes:

{notes}

Generate:

1. Quick Revision

2. Important Points

3. Keywords

4. 5 Important Coding Questions with Answers

5. 5 Important Interview Questions with Answers

6. ASCII Mind Map

7. ASCII Flow Chart

8. Last Minute Revision Tips

9. Common Mistakes

10. Time Complexity Table

11. Revision Checklist

Return ONLY VALID JSON.

{{
  ""quickRevision"":"""",

  ""importantPoints"":[
      """"
  ],

  ""keywords"":[
      """"
  ],

  ""codingQuestions"":[
      {{
         ""question"":"""",
         ""answer"":""""
      }}
  ],

  ""interviewQuestions"":[
      {{
         ""question"":"""",
         ""answer"":""""
      }}
  ],

  ""mindMap"":"""",

  ""flowChart"":"""",

  ""revisionTips"":[
      """"
  ],

  ""commonMistakes"":[
      """"
  ],

  ""complexityTable"":[
      {{
          ""operation"":"""",
          ""complexity"":""""
      }}
  ],

  ""checklist"":[
      """"
  ]
}}
";

            var requestBody = new
            {
                model = "llama-3.1-8b-instant",

                temperature = 0.2,

                response_format = new
                {
                    type = "json_object"
                },

                messages = new[]
                {
            new
            {
                role="user",
                content=prompt
            }
        }
            };

            var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.groq.com/openai/v1/chat/completions"
            );

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    apiKey
                );

            request.Content =
                new StringContent(
                    JsonConvert.SerializeObject(requestBody),
                    Encoding.UTF8,
                    "application/json"
                );

            var response =
                await _httpClient.SendAsync(request);

            var content =
                await response.Content.ReadAsStringAsync();

            dynamic result =
                JsonConvert.DeserializeObject(content);

            var json =
                result?.choices?[0]?.message?.content?.ToString();

            json = json
                .Replace("```json", "")
                .Replace("```", "")
                .Trim();

            return JsonConvert.DeserializeObject<RevisionResponseDto>(json);
        }




    }

}
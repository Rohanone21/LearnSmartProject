using CourseService.DTOS;
using CourseService.Service;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Data;

namespace CourseService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CoursesController : ControllerBase
    {
        private readonly ICourseService _courseService;
       private readonly IEmailService _emailService;

        public CoursesController(ICourseService courseService, IEmailService emailService)
        {
            _courseService = courseService;
            _emailService = emailService;
        }

        [HttpPost]
        public async Task<IActionResult> CreateCourse([FromBody] CreateCourseDto dto)
        {
            try
            {
                var tutorId = Guid.NewGuid();
                var result = await _courseService.CreateCourse(dto, tutorId);
                return Ok(result);
            }
            catch(Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        
        [HttpGet]
        public async Task<IActionResult> GetAllCourses()
        {
            var result = await _courseService.GetAllCourses();
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetCourseById(int id)
        {
            var result = await _courseService.GetCourseById(id);
            if (result == null)
            {
                return NotFound("Course not found");
            }
            return Ok(result);
        }


        // ✅ UPDATE COURSE

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCourse(int id, UpdateCourseDto dto)
        {
            try
            {
                var tutorId = 0;
                var result = await _courseService.UpdateCourse(id, dto, tutorId);
                if (result == null)
                {
                    return NotFound("Course not found or update failed");
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // ✅ DELETE COURSE
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCourse(int id)
        {
            try
            {
                var tutorId =0;
                var result = await _courseService.DeleteCourse(id, tutorId);
                if (!result)
                {
                    return NotFound("Course not found or delete failed");
                }
                return Ok(new { message = "Course deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [HttpGet("{id}/quiz")]

        public async Task<IActionResult> GenerateQuizByCourseId(int id)
        {
            try
            {
                var course = await _courseService.GetCourseById(id);
                if (course == null || string.IsNullOrEmpty(course.Notes))
                {
                    
                    return BadRequest("No notes available for this course");
                }
                var quiz = await _courseService.GenerateQuizFromNotes(course.Notes);
                return Ok(quiz);

            }
            catch (Exception ex)
            {
                return StatusCode(500,ex.Message);
            }
        }

        [HttpPost("{id}/ask")]
        public async Task<IActionResult> AskDoubt(int id, [FromBody] AskDoubtRequestDto request)
        {
            try
            {
                var course = await _courseService.GetCourseById(id);
                if (course == null || string.IsNullOrEmpty(course.Notes))
                {
                    return BadRequest("Course or notes not found");
                }
                var answer = await _courseService.AskDoubtFromCourse(course.Notes,request.Question);

                var response = new AskDoubtResponseDto
                {

                    Question=request.Question,
                    Answer=answer
                };
                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500,ex.Message);  
            }
        }


        [HttpGet("{id}/coding-problem")]

        public async Task<IActionResult> GetProblem(int id)
        {
            var course = await _courseService.GetCourseById(id);
            if (course == null)
            {
                return BadRequest();
            }
            var problem = await _courseService.GenerateCodingProblem(course.Topic);
            return Ok(problem);


        }


        [HttpPost("{id}/submit")]
        public async Task<IActionResult> SubmitCode(int id, [FromBody] CodeSubmissionDto dto)
        {
            try
            {
                if (dto == null || string.IsNullOrWhiteSpace(dto.Code))
                    return BadRequest("Code is required");

                var course = await _courseService.GetCourseById(id);
                if (course == null)
                    return NotFound("Course not found");

                var result = await _courseService.EvaluateCode(
                    course.Topic,
                    dto.Code,
                    dto.Language
                );

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [HttpGet("{id}/study-plan")]

        public async Task<IActionResult> GetStudyPlan(int id, [FromQuery] int days)
        {
            var course = await _courseService.GetCourseById(id);
            if (course == null)
            {
                return NotFound("course not found");
            }
            var plan= await _courseService.GenerateStudyPlan(course.Topic,days);
            return Ok(plan);
        }



        [HttpPost("{id}/study-day-notes")]

   public async Task<IActionResult> GenerateDaywiseNotes(int id, [FromBody] StudyPlanDayDto dto)
        {
            var course= await _courseService.GetCourseById(id);

            if (course == null)
            {
                return NotFound("Course Content Not Found");
            }

            var result = await _courseService.GenerateDayNotes(course.Topic, dto.DayNumber, dto.Title);
            return Ok(result);
        }

        [HttpPost("study-plan/day-quiz")]

        public async Task<IActionResult> GenerateStudyDayQuiz([FromBody] GenerateStudyDayQuizRequestDto dto)
        {
            var result = await _courseService.GenerateStudyDayQuiz(
            dto.DayNumber,
            dto.DayTitle,
            dto.Notes);
            return Ok(result);
        }

        [HttpPost("interview-question")]

        public async Task<IActionResult> GenerateInterviewQuestions([FromBody] GenerateInterviewQuestionRequestDto dto)
        {
            var result = await _courseService.GenerateInterviewQuestions(dto.CompanyName,dto.Topic,dto.NumberOfQuestions);
            return Ok(result);
        }



        [HttpPost("company-coding")]

        public async Task<IActionResult> GenerateCompanyCoding([FromBody] CompanyCodingRequestDto dto)
        {

            var result= await _courseService.GenerateCompanyCodingQuestions(dto.CompanyName,dto.Topic,dto.NumberOfQuestions);
            return Ok(result);
        }


        [HttpPost("study-day-coding")]
        public async Task<IActionResult> GenerateStudyDayCoding([FromBody] StudyDayCodingRequestDto dto)
        {
          
            var result = await _courseService.GenerateDayCodingQuestion(dto.DayNumber, dto.DayTitle);
            return Ok(result);
        
        
        }

        [HttpPost("assessment")]
        public async Task<IActionResult> CreateAssessment(CreateAssessmentDto dto)
        {
            Guid tutorId = Guid.NewGuid();
            var result = await _courseService.CreateAssessment(dto, tutorId);
            return Ok(result);
        }


        [HttpPost("assessment/submit")]
        public async Task<IActionResult> SubmitAssessment(SubmitAssessmentDto dto)
        {
            var result = await _courseService.SubmitAssessment(dto);
            return Ok(result);
        }


        [HttpGet("tutor-results/{tutorId}")]
        public async Task<IActionResult> GetTutorResults(Guid tutorId)
        {
            var data = await _courseService.GetTutorAssessmentResults(tutorId);
            return Ok(data);
        }


        [HttpPost("Generate-Question-Bank")]
        public async Task<IActionResult> GenerateQuestionBank([FromBody]QuestionBankRequestDto dto)
        {
            try
            {
                if(string.IsNullOrEmpty(dto.Topic) || string.IsNullOrEmpty(dto.Email))
                {
                    return BadRequest("Topic and Email are required");
                }
                var bank=await _courseService.GenerateQuestionBank(dto.Topic);
                if(!string.IsNullOrEmpty(dto.Email))
                {
                    await _courseService.SendQuestionBankEmail(dto.Email, bank);
                }
                return Ok(bank);

            }
            catch(Exception ex)
            {
                return StatusCode(500,ex.Message);
            }
           
        }

        [HttpPost("Question")]

        public async Task<IActionResult> GenerateQuestion([FromBody] StartInterviewDto dto)
        {
            try
            {
                var result = await _courseService.GenerateInterviewQuestion(dto.topic,dto.Role, dto.Company, dto.NumberOfQuestions);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }


        [HttpPost("evaluate")]

        public async Task<IActionResult> EvaluateAnswer([FromBody] InterviewAnswerDto dto)
        {
            try
            {
                var result = await _courseService.EvaluateInterviewAnswer(dto);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);

            }

        }

        [HttpPost("Final-result")]

        public async Task<IActionResult> FinalResult([FromBody] FinalInterviewRequest dto)
        {
            try
            {
                var result=await _courseService.GenerateFinalInterviewResult(dto.Role,dto.totalQuestions,dto.Results);
                return Ok(result);
            }
            catch (Exception ex)
            {
             return BadRequest(ex.Message);
            }
        }

        [HttpPost("Send-interview-result")]
        public async Task<IActionResult> SendInterviewResult([FromBody] FinalInterviewRequest dto)
        {
            var Result= await _courseService.GenerateFinalInterviewResult(dto.Role, dto.totalQuestions,dto.Results);
            await  _emailService.SendInterviewResultEmail(dto.Email,Result);
            return Ok(Result);
        }

        [HttpPost("Generate-notes-summary")]

        public async Task<IActionResult> GenerateNotesSummary([FromBody] NotesRequestDto dto)
        {
            var result = await _courseService.GenerateNotesSummary(dto.content);
            return Ok(result);
        }


        [HttpPost("Generate-revision")]

        public async Task<IActionResult> GenerateRevision(RevisionRequestDto dto)
        {
            var data = await _courseService.GenerateRevision(dto.Notes);
            return Ok(data);
        }
    }
}
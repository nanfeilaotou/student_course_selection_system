using System;

namespace CourseSelectionSystem.Core.Models
{
    public class Message
    {
        public int MessageID { get; set; }
        public string SenderID { get; set; }
        public string ReceiverID { get; set; }
        public string Content { get; set; }
        public DateTime SendTime { get; set; }
        public bool IsRead { get; set; }

        // 辅助显示字段（非数据库直接字段）
        public string SenderName { get; set; }
    }
}
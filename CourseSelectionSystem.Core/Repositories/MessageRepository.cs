using CourseSelectionSystem.Core.Data;
using CourseSelectionSystem.Core.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Core.Repositories
{
    public class MessageRepository
    {
        private readonly Database _database;

        public MessageRepository(Database database)
        {
            _database = database;
        }

        // 发送留言
        public async Task<int> SendMessageAsync(Message msg)
        {
            var sql = @"INSERT INTO Message (SenderID, ReceiverID, Content, SendTime, IsRead) 
                        VALUES (@SenderID, @ReceiverID, @Content, @SendTime, 0)";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@SenderID", msg.SenderID),
                new SqlParameter("@ReceiverID", msg.ReceiverID),
                new SqlParameter("@Content", msg.Content),
                new SqlParameter("@SendTime", DateTime.Now)
            };
            return await _database.ExecuteNonQueryAsync(sql, parameters);
        }

        // 获取某人的收件箱（连表查询发送者的名字，体验更好）
        public async Task<List<Message>> GetMessagesByReceiverAsync(string receiverId)
        {
            // 巧用 LEFT JOIN，无论是老师还是学生发来的，都能查出名字
            var sql = @"
                SELECT m.*, 
                       ISNULL(s.SNAME, t.TNAME) as SenderName
                FROM Message m
                LEFT JOIN Student s ON m.SenderID = s.SNO
                LEFT JOIN Teacher t ON m.SenderID = t.TNO
                WHERE m.ReceiverID = @ReceiverID
                ORDER BY m.SendTime DESC";

            var parameters = new SqlParameter[] { new SqlParameter("@ReceiverID", receiverId) };
            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);

            var messages = new List<Message>();
            foreach (DataRow row in dataTable.Rows)
            {
                messages.Add(new Message
                {
                    MessageID = Convert.ToInt32(row["MessageID"]),
                    SenderID = row["SenderID"].ToString(),
                    ReceiverID = row["ReceiverID"].ToString(),
                    Content = row["Content"].ToString(),
                    SendTime = Convert.ToDateTime(row["SendTime"]),
                    IsRead = Convert.ToBoolean(row["IsRead"]),
                    SenderName = row["SenderName"].ToString() // 附加属性
                });
            }
            return messages;
        }

        // 标记已读
        public async Task<int> MarkAsReadAsync(int messageId)
        {
            var sql = "UPDATE Message SET IsRead = 1 WHERE MessageID = @MsgID";
            return await _database.ExecuteNonQueryAsync(sql, new SqlParameter[] { new SqlParameter("@MsgID", messageId) });
        }
    }
}
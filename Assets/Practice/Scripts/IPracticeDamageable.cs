
public interface IPracticeDamageable //interface là một cái khung định nghĩa ra các hành vi mà một class có thể implement
{
    bool IsDead { get; }
    void TakeDamage(float damage);//giảm máu
}
